using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Assets/Models/The Lord.prefab: Gerald as he truly is. After GeraldParts and GeraldShop, because he wears his own brain, heart and hat; after DeadFriends, for what hangs on his belt.
public static class LordModel
{
    public const string Name = "The Lord";

    static readonly List<Mesh> meshes = new List<Mesh>();
    static Transform root;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static string Which(float side) => side < 0f ? " L" : " R";

    [MenuItem("Hotel/Night/The lord")]
    static void Again() => Debug.Log(Build());

    public static string Build()
    {
        meshes.Clear();
        root = new GameObject(Name).transform;
        var lord = root.gameObject.AddComponent<Lord>();
        LordBones bones = lord.Bones = new LordBones();
        bones.Hips = Joint("Hips", root, LordBody.Hips);
        bones.Belly = Joint("Belly", bones.Hips, LordBody.Belly);
        bones.Chest = Joint("Chest", bones.Belly, LordBody.Chest);
        bones.Neck = Joint("Neck", bones.Chest, LordBody.Neck);
        bones.Head = Joint("Head", bones.Neck, LordBody.Head);
        bones.Torso = Skin(LordBody.Torso(Binds(bones.Hips, bones.Belly, bones.Chest, bones.Neck, bones.Head)), bones.Hips, bones.Belly, bones.Chest, bones.Neck, bones.Head);
        Rigid(Lit("Rags", LordBody.Rags(), 5000), bones.Chest);
        (bones.Arms, bones.Legs, bones.Fingers) = (new Walker.Limb[2], new Walker.Limb[2], new Transform[20]);
        foreach (float side in DemonHead.Sides)
        {
            int i = side < 0f ? 0 : 1;
            Transform upper = Joint("Upper arm" + Which(side), bones.Chest, LordBody.Shoulder(side)), lower = Joint("Lower arm" + Which(side), upper, LordBody.Elbow(side)), hand = Joint("Hand" + Which(side), lower, LordBody.Wrist(side));
            bones.Arms[i] = new Walker.Limb { Upper = upper, Lower = lower, End = hand };
            for (int f = 0; f < 5; f++)
            {
                bones.Fingers[i * 10 + f * 2] = Joint($"Finger {f}{Which(side)}", hand, LordBody.Knuckle(f, side));
                bones.Fingers[i * 10 + f * 2 + 1] = Joint($"Finger tip {f}{Which(side)}", bones.Fingers[i * 10 + f * 2], LordBody.Middle(f, side));
            }
            Transform[] arm = new[] { upper, lower, hand }.Concat(bones.Fingers.Skip(i * 10).Take(10)).ToArray();
            Skin(LordBody.Arm(side, Binds(arm)), arm);
            Transform thigh = Joint("Upper leg" + Which(side), bones.Hips, LordBody.Hip(side)), shin = Joint("Lower leg" + Which(side), thigh, LordBody.Knee(side)), foot = Joint("Foot" + Which(side), shin, LordBody.Ankle(side));
            bones.Legs[i] = new Walker.Limb { Upper = thigh, Lower = shin, End = foot };
            Skin(LordBody.Leg(side, Binds(thigh, shin, foot)), thigh, shin, foot);
        }
        Head(bones);
        Inside(bones);
        Chain(bones);
        lord.GrabHand = Joint("Grab hand", bones.Arms[1].End, LordBody.Wrist(1f) + V(0f, -0.14f, 0.045f));
        lord.BombSeat = Joint("Bomb seat", root, V(0f, 1.35f, 0.62f));
        lord.Heads = Trophies();
        Lights(lord);
        lord.Mouth = StorySetup.Sound(bones.Head.gameObject, 2.5f);
        return Save();
    }

    static void Head(LordBones bones)
    {
        Volume whole = LordHead.Whole();
        (bones.Halves, bones.Eyes, bones.Lids, bones.Faces, bones.Fangs) = (new Transform[2], new Transform[2], new Transform[2], new SkinnedMeshRenderer[2], new Transform[LordHead.Fangs * 2]);
        bones.Gullet = Rigid(Keep(LordHead.Gullet()), bones.Head);
        foreach (float side in DemonHead.Sides)
        {
            int i = side < 0f ? 0 : 1;
            Transform half = bones.Halves[i] = Joint("Half" + Which(side), bones.Head, bones.Head.position + LordHead.HingeAt(side));
            bones.Faces[i] = Skin(LordHead.Half(side));
            bones.Faces[i].transform.SetParent(half, false);
            Vector3 off = LordHead.EyeAt(side) - LordHead.HingeAt(side);
            bones.Eyes[i] = Rigid(Lit("Eye" + Which(side), LordHead.Eye(side)), half);
            bones.Eyes[i].localPosition = off;
            bones.Lids[i] = Rigid(Lit("Lid" + Which(side), LordHead.Lid(side)), half);
            bones.Lids[i].localPosition = off;
            for (int f = 0; f < LordHead.Fangs; f++)
            {
                (Vector3 at, Sculpt fang) = LordHead.Fang(whole, side, f);
                Transform one = bones.Fangs[i * LordHead.Fangs + f] = Rigid(Lit($"Fang {f}{Which(side)}", fang), half);
                one.localPosition = at - LordHead.HingeAt(side);
            }
        }
        // The hat of his holiday, on his left half.
        var window = AssetDatabase.LoadAssetAtPath<GameObject>(Model.Folder + "/Gerald at the window.prefab");
        MeshFilter hat = window.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "Hat");
        bones.Hat = Joint("Hat", bones.Halves[0], bones.Head.position + LordHead.HatAt);
        bones.Hat.localScale = Vector3.one * LordHead.Size * 0.96f;
        bones.Hat.localRotation = Quaternion.Euler(-9f, 20f, -9f);
        bones.Hat.gameObject.AddComponent<MeshFilter>().sharedMesh = hat.sharedMesh;
        bones.Hat.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        bones.Stitches = Enumerable.Range(0, LordHead.Stitches).Select(i => Rigid(Lit("Stitch " + i, LordHead.Stitch(whole, i)), bones.Head)).ToArray();
        foreach (Transform stitch in bones.Stitches) stitch.gameObject.SetActive(false);
    }

    // What they brought him, where it belongs.
    static void Inside(LordBones bones)
    {
        bones.Brain = Worn("Gerald brain", "Brain", bones.Head, V(0f, 0.215f, -0.012f) * LordHead.Size, Quaternion.identity, 0.25f);
        bones.Heart = Worn("Gerald heart", "Heart", bones.Chest, V(0.01f, 2.29f, 0.045f) - LordBody.Chest, Quaternion.Euler(-8f, 10f, 12f), 0.24f);
        bones.Ribs = new Transform[LordBody.Ribs * 2];
        foreach (float side in DemonHead.Sides)
            for (int i = 0; i < LordBody.Ribs; i++)
            {
                Transform rib = bones.Ribs[(side < 0f ? 0 : LordBody.Ribs) + i] = Rigid(Lit($"Rib {i}{Which(side)}", LordBody.Rib(i, side)), bones.Chest);
                rib.localPosition = LordBody.RibAt(i, side) - LordBody.Chest;
            }
    }

    static Transform Worn(string prefab, string part, Transform on, Vector3 at, Quaternion turn, float size)
    {
        var from = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{prefab}.prefab");
        MeshFilter mesh = from.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == part);
        Bounds box = mesh.sharedMesh.bounds;
        Transform holder = Joint("Worn " + part, on, on.position + at);
        holder.localRotation = turn;
        Transform made = new GameObject(part).transform;
        made.SetParent(holder, false);
        float scale = size / Mathf.Max(box.size.x, box.size.y, box.size.z);
        (made.localScale, made.localPosition) = (Vector3.one * scale, -box.center * scale);
        made.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
        made.gameObject.AddComponent<MeshRenderer>().sharedMaterials = mesh.GetComponent<MeshRenderer>().sharedMaterials;
        return holder;
    }

    static void Chain(LordBones bones)
    {
        bones.Chain = new Transform[6];
        Transform before = bones.Arms[1].Lower;
        Vector3 at = LordBody.Wrist(1f) + V(0.02f, 0.075f, -0.085f);
        for (int i = 0; i < bones.Chain.Length; i++)
        {
            Transform link = Rigid(Lit("Link " + i, LordBody.ChainLink(i)), before);
            link.position = at;
            (bones.Chain[i], before) = (link, link);
            at += Vector3.down * LordBody.LinkLong;
        }
    }

    // Of each of them the head and a shoe, and hair in their own colour. LordHeads hangs them up.
    static LordHeads Trophies()
    {
        var heads = root.gameObject.AddComponent<LordHeads>();
        heads.Trophies = Enumerable.Range(0, Crew.Most).Select(who =>
        {
            var body = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{Goods.Of(Goods.BodyOf(who)).Name}.prefab").transform;
            Transform holder = Joint("Trophy " + who, root, Vector3.zero);
            Transform Of(string part)
            {
                Transform made = Rigid(body.Find(part).GetComponent<MeshFilter>().sharedMesh, holder);
                made.gameObject.SetActive(false);
                return made;
            }
            Transform head = Of("Taken"), shoe = Of("Shoe");
            Bounds h = head.GetComponent<MeshFilter>().sharedMesh.bounds, s = shoe.GetComponent<MeshFilter>().sharedMesh.bounds;
            Paint hair = DeadFriends.HairOf(who);
            var tie = new Sculpt();
            // Two that go around each other.
            foreach (float side in DemonHead.Sides) tie.Tube(hair, Enumerable.Range(0, 9).Select(i => { float a = i * 1.15f; return V(side * 0.0055f * Mathf.Cos(a), -i / 8f, side * 0.0055f * Mathf.Sin(a)); }).ToArray(), _ => 0.0072f, 5);
            var end = new Sculpt();
            foreach (float side in DemonHead.Sides) end.Tube(hair, new[] { V(side * 0.004f, 0f, 0f), V(side * 0.011f, -0.5f, 0.004f), V(side * 0.007f, -1.04f, 0f) }, t => 0.0062f * (1f - 0.5f * t), 4);
            return new LordHeads.Trophy
            {
                Head = head, Shoe = shoe, Tie = Rigid(Lit("Tie " + who, tie), holder), Ends = Rigid(Lit("Ends " + who, end), holder),
                HeadTop = h.max.y - 0.012f, HeadLong = h.max.y - 0.03f, ShoeTop = s.max.y - 0.01f, ShoeLong = s.size.y - 0.03f,
            };
        }).ToArray();
        return heads;
    }

    // Only on him, so that he is a figure in any dark: one from the side of whoever looks, one cold edge behind him, and one in his chest that others see too.
    static void Lights(Lord lord)
    {
        foreach (Renderer part in root.GetComponentsInChildren<Renderer>(true)) part.renderingLayerMask |= DemonLook.Own;
        Light Make(string name, Transform on, Vector3 at, string color, float much, float range, uint layers)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(on, false);
            light.transform.localPosition = at;
            ColorUtility.TryParseHtmlString(color, out Color tint);
            (light.type, light.color, light.intensity, light.range, light.shadows) = (LightType.Point, tint, much, range, LightShadows.None);
            light.GetUniversalAdditionalLightData().renderingLayers = layers;
            return light;
        }
        lord.Sheen = Make("Sheen", root, V(1.2f, 3f, 1.8f), "#ffdcb8", 6f, 6f, DemonLook.Own);
        lord.Rim = Make("Rim", root, V(-1.1f, 3.2f, -1.3f), "#8fb0ff", 9f, 6f, DemonLook.Own);
        lord.Glow = Make("Heart light", lord.Bones.Chest, V(0f, 2.3f, 0.12f) - LordBody.Chest, "#ff3a20", 0f, 1.4f, 1u | DemonLook.Own);
    }

    // ---- The making of it

    static Transform Joint(string name, Transform parent, Vector3 at)
    {
        Transform joint = new GameObject(name).transform;
        joint.SetParent(parent, false);
        joint.position = at;
        return joint;
    }

    static Matrix4x4[] Binds(params Transform[] bones) => Array.ConvertAll(bones, bone => bone.worldToLocalMatrix);

    static Mesh Keep(Mesh mesh)
    {
        meshes.Add(mesh);
        return mesh;
    }

    static Mesh Lit(string name, Sculpt sculpt, int most = int.MaxValue) => Keep(new GiantCast().Add(sculpt, most, p => 0.35f).ToMesh(name));

    static Transform Rigid(Mesh mesh, Transform parent)
    {
        Transform part = new GameObject(mesh.name).transform;
        part.SetParent(parent, false);
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        return part;
    }

    static SkinnedMeshRenderer Skin(Mesh mesh, params Transform[] bones)
    {
        Keep(mesh);
        var skin = new GameObject(mesh.name).AddComponent<SkinnedMeshRenderer>();
        skin.transform.SetParent(root, false);
        (skin.sharedMesh, skin.sharedMaterial, skin.skinnedMotionVectors) = (mesh, Model.Clay(), false);
        if (bones.Length > 0) (skin.bones, skin.rootBone) = (bones, bones[0]);
        // Wherever a limb goes, it stays inside this.
        skin.localBounds = bones.Length > 0 ? new Bounds(Vector3.zero, Vector3.one * 3.4f) : new Bounds(mesh.bounds.center, mesh.bounds.size + Vector3.one * 0.3f);
        return skin;
    }

    static string Save()
    {
        string file = $"{Model.Folder}/{Name} meshes.asset", path = $"{Model.Folder}/{Name}.prefab";
        AssetDatabase.DeleteAsset(file);
        AssetDatabase.CreateAsset(meshes[0], file);
        for (int i = 1; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], file);
        long Of(Mesh mesh) => mesh.GetIndexCount(0) / 3;
        string said = $"{path}: {meshes.Sum(Of):N0} triangles in {meshes.Count} meshes ({string.Join(", ", meshes.Where(m => Of(m) > 1500).Select(m => $"{m.name} {Of(m)}"))}), 3 lights";
        PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
        UnityEngine.Object.DestroyImmediate(root.gameObject);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return said;
    }
}
