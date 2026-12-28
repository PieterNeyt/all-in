using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Puts the man in the tree together, with everything that moves on him, and the heart that somebody carries away.
public static class WoodsTrunkModel
{
    public const string Name = "Woods trunk";
    // How deep the roots of his head go back into the wood, as he measures.
    const float Reach = 0.3f;
    const int Me = 4;
    static readonly Quaternion Hangs = Quaternion.Euler(16f, -6f, 9f);
    static readonly Vector3 Neck = new Vector3(0f, 0.6f, 0.08f);
    // Around the hole in his chest, in the order of WoodsMap.Root.
    static readonly Vector3[] From = { V(-0.055f, 0.31f, 0.11f), V(0.055f, 0.31f, 0.11f), V(-0.05f, 0.4f, 0.11f), V(0.05f, 0.4f, 0.11f) };

    static string File => $"{Model.Folder}/{Name} meshes.asset";
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Woods/The man in the tree")]
    static void Again() => Debug.Log(All());

    public static string All() => string.Join("\n", Model.Report(Heart(), 12000), Model.Report(Trunk(), 160000));

    static GameObject Heart()
    {
        Sculpt s = WoodsTrunkCore.Heart();
        const float worth = 1.6f;
        Sculpt.Lighten(worth, s);
        var model = new Model(Goods.Of(Good.WoodHeart).Name);
        // It is looked at in the hand, so it keeps what Lighten left.
        Model.ForFilm = true;
        try { model.Part("Body", null, Vector3.zero, s).gameObject.AddComponent<WoodsTrunkHeart>(); }
        finally { Model.ForFilm = false; }
        Slim.Levels(model.Root.GetComponentInChildren<MeshFilter>().sharedMesh, worth);
        return model.Save();
    }

    static GameObject Trunk()
    {
        var model = new Model(Name);
        AssetDatabase.CreateAsset(new Mesh { name = Name }, File);
        Transform whole = model.Joint("Whole", null, Vector3.zero);
        var man = whole.parent.gameObject.AddComponent<WoodsTrunk>();
        man.Whole = whole.gameObject;

        // ---- The tree
        Still(model, "Rings", whole, WoodsTrunkWood.Disc(), 0f);
        Still(model, "Bark", whole, WoodsTrunkWood.Bark(), 0f);
        Still(model, "Splits", whole, WoodsTrunkWood.Splits(), 0f);
        Still(model, "Splinters", whole, WoodsTrunkWood.Splinters(), 0f);
        Still(model, "Feet", whole, WoodsTrunkWood.Feet(), 0f);
        man.HeartIn = WoodsTrunkWood.Large(WoodsTrunkShape.Heart);
        man.Veins = new WoodsTrunkVeins { Filter = Still(model, "Veins", whole, WoodsTrunkWood.Veins(), 0f).GetComponent<MeshFilter>(), From = man.HeartIn };

        // ---- The man
        man.Body = Body(model, whole);
        Transform head = man.Head = model.Joint("Head", whole, WoodsTrunkWood.Large(Neck), Hangs);
        head.localScale = Vector3.one * WoodsTrunkWood.Man;
        // Everything of his head is measured from his face, and it turns around his neck.
        Transform inHead = head;
        Person[] friends = Enumerable.Range(0, Me).Select(i => TripBodies.Of((Speaker)i)).ToArray();
        var face = new WoodsTrunkFace();
        man.Face = Face(model, inHead, face, friends);
        Still(model, "Skull", inHead, Moved(WoodsTrunkFace.Skull(Reach)), 1.8f);
        man.Eyes = face.Eyes.Select((at, i) => Still(model, "Eye " + i, inHead, WoodsTrunkFace.Eye(), 0f, at - WoodsTrunkFace.Neck)).ToArray();
        man.FriendEyes = friends.SelectMany(who => new[] { WoodsTrunkFace.EyeOf(who, 0) - WoodsTrunkFace.Neck, WoodsTrunkFace.EyeOf(who, 1) - WoodsTrunkFace.Neck }).ToArray();
        man.Friends = friends.Select(who =>
        {
            GameObject own = Still(model, "Own " + who.Role, inHead, Moved(WoodsTrunkFace.Own(who)), 1.2f).gameObject;
            own.SetActive(false);
            return own;
        }).ToArray();

        // ---- What comes out of him
        man.HeartOut = man.HeartIn + V(0f, -0.03f, 0.33f);
        man.HeartLarge = 1.35f;
        man.Heart = model.Joint("Heart", whole, man.HeartIn);
        Mesh heart = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{Goods.Of(Good.WoodHeart).Name}.prefab").GetComponentInChildren<MeshFilter>().sharedMesh;
        Shown(model.Joint("Body", man.Heart, -WoodsTrunkCore.Middle), heart);
        man.HeartStrings = Still(model, "Strings of the heart", whole, WoodsTrunkCore.Strings(9), 0f);
        man.HeartStrings.gameObject.SetActive(false);
        man.Roots = Enumerable.Range(0, Me).Select(i => Root(model, whole, i)).ToArray();
        (man.Shoulder, man.Arm) = Arm(model, whole);

        Light lamp = man.Lamp = model.Joint("Glow", whole, man.HeartIn + V(0f, 0.05f, 0.45f)).gameObject.AddComponent<Light>();
        (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, new Color(1f, 0.13f, 0.06f), 3.2f, 0.5f, LightShadows.None);

        // Nobody walks into the tree or through him.
        var wood = whole.gameObject.AddComponent<BoxCollider>();
        (wood.center, wood.size) = (V(0f, 3f, WoodsTrunkWood.Front - 3.9f), V(10.6f, 7f, 7.7f));
        var chest = whole.gameObject.AddComponent<CapsuleCollider>();
        (chest.center, chest.radius, chest.height) = (V(0f, 1.2f, WoodsTrunkWood.Front + 0.02f), 0.36f, 2.6f);
        return model.Save();
    }

    static Sculpt Moved(Sculpt s)
    {
        for (int i = 0; i < s.Count; i++) s.Points[i] -= WoodsTrunkFace.Neck;
        return s;
    }

    static void Shown(Transform joint, Mesh mesh)
    {
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
    }

    // Worth 0: it was made with the triangles that it needs, and only gets simpler from afar.
    static Transform Still(Model model, string name, Transform parent, Sculpt s, float worth, Vector3 at = default)
    {
        if (worth > 0f) Sculpt.Lighten(worth, s);
        Mesh mesh = s.ToMesh(name);
        Slim.Levels(mesh, Mathf.Max(1f, worth));
        AssetDatabase.AddObjectToAsset(mesh, File);
        Transform joint = model.Joint(name, parent, at);
        Shown(joint, mesh);
        return joint;
    }

    static SkinnedMeshRenderer Moving(Model model, string name, Transform parent, Mesh mesh, Bounds bounds)
    {
        AssetDatabase.AddObjectToAsset(mesh, File);
        var skin = model.Joint(name, parent, Vector3.zero).gameObject.AddComponent<SkinnedMeshRenderer>();
        (skin.sharedMesh, skin.sharedMaterial, skin.localBounds) = (mesh, Model.Clay(), bounds);
        return skin;
    }

    static Mesh WithShapes(string name, float worth, Sculpt[] all, string[] names)
    {
        Sculpt.Lighten(worth, all);
        Sculpt rest = all[0];
        Mesh mesh = rest.ToMesh(name);
        Slim.Levels(mesh, worth, all.Skip(1).Select(s => s.Points.ToArray()).ToArray());
        for (int i = 1; i < all.Length; i++) mesh.AddBlendShapeFrame(names[i - 1], 100f, all[i].Points.Select((p, k) => p - rest.Points[k]).ToArray(), all[i].Normals.Select((n, k) => n - rest.Normals[k]).ToArray(), null);
        return mesh;
    }

    static SkinnedMeshRenderer Body(Model model, Transform whole)
    {
        Sculpt rest = WoodsTrunkShape.Build();
        rest.Coat(0, WoodsTrunkShape.Look);
        Sculpt[] all = { rest, As(rest, WoodsTrunkShape.Breath), As(rest, WoodsTrunkShape.Strain) };
        foreach (Sculpt s in all) s.Move(0, V(0f, WoodsTrunkWood.Hips, WoodsTrunkWood.Front), Quaternion.identity, WoodsTrunkWood.Man);
        return Moving(model, "Man", whole, WithShapes("Man", 5.5f, all, new[] { "Breath", "Strain" }), new Bounds(V(0f, 1.4f, WoodsTrunkWood.Front), V(4f, 3.6f, 1.6f)));
    }

    static Sculpt As(Sculpt rest, Func<Vector3, Vector3> way)
    {
        var s = new Sculpt();
        for (int i = 0; i < rest.Count; i++) s.Add(way(rest.Points[i]), rest.Normals[i], Sculpt.Living);
        return s;
    }

    static SkinnedMeshRenderer Face(Model model, Transform head, WoodsTrunkFace face, Person[] friends)
    {
        Sculpt[] all = face.Build(friends);
        foreach (Sculpt s in all) Moved(s);
        string[] names = WoodsTrunkFace.Shapes.Concat(friends.Select(f => f.Role.ToString())).ToArray();
        return Moving(model, "Face", head, WithShapes("Face", 3.4f, all, names), new Bounds(V(0f, 0.1f, 0.05f), V(0.4f, 0.5f, 0.4f)));
    }

    // Which bones hold a point follows from where it is, before anything is bent.
    static Mesh Boned(string name, Sculpt s, float worth, Func<Vector3, BoneWeight> weight, Vector3[] bones)
    {
        Sculpt.Lighten(worth, s);
        Mesh mesh = s.ToMesh(name);
        Slim.Levels(mesh, worth);
        mesh.boneWeights = Array.ConvertAll(mesh.vertices, p => weight(p));
        mesh.bindposes = Array.ConvertAll(bones, b => Matrix4x4.Translate(-b));
        return mesh;
    }

    static WoodsTrunkRoot Root(Model model, Transform whole, int number)
    {
        const float step = WoodsTrunkRoot.Long / (WoodsTrunkRoot.Count - 1);
        Vector3[] bones = Enumerable.Range(0, WoodsTrunkRoot.Count).Select(i => V(0f, 0f, i * step)).ToArray();
        Mesh mesh = Boned($"Root {number}", WoodsTrunkCore.Root(number), 1.6f, p =>
        {
            float at = Mathf.Clamp(p.z / step, 0f, WoodsTrunkRoot.Count - 1.001f);
            int i = (int)at;
            return new BoneWeight { boneIndex0 = i, weight0 = 1f - at + i, boneIndex1 = i + 1, weight1 = at - i };
        }, bones);
        Transform joint = model.Joint($"Root {number}", whole, Vector3.zero);
        SkinnedMeshRenderer skin = Moving(model, "Skin", joint, mesh, new Bounds(V(0f, 0.9f, 4f), V(9f, 2.6f, 7f)));
        Transform[] made = bones.Select((b, i) => model.Joint($"Bone {i}", joint, b)).ToArray();
        skin.bones = made;
        // From him to the path is +z here, so the turns of WoodsMap stay as they are.
        Vector3 grip = Quaternion.Inverse(Quaternion.LookRotation(WoodsMap.Face)) * (WoodsMap.Root(number) - WoodsMap.Trunk);
        return new WoodsTrunkRoot { Whole = joint.gameObject, Bones = made, Strings = Still(model, "Strings", joint, WoodsTrunkCore.Strings(number), 0f), From = WoodsTrunkWood.Large(From[number]), Grip = grip };
    }

    static (Transform shoulder, WoodsTrunkGrip arm) Arm(Model model, Transform whole)
    {
        Transform shoulder = model.Joint("Arm", whole, WoodsTrunkWood.Large(WoodsTrunkShape.Shoulder));
        shoulder.localScale = Vector3.one * WoodsTrunkWood.Man;
        Vector3[] at = Enumerable.Range(0, WoodsTrunkArm.Bones).Select(WoodsTrunkArm.Joint).ToArray();
        SkinnedMeshRenderer skin = Moving(model, "Skin", shoulder, Boned("Arm", WoodsTrunkArm.Build(), 1.6f, WoodsTrunkArm.Weight, at), new Bounds(Vector3.zero, Vector3.one * 1.6f));
        var bones = new Transform[at.Length];
        for (int i = 0; i < at.Length; i++)
        {
            // Every finger hangs on the hand, its second joint on the first.
            int above = i < 3 ? i - 1 : (i - 3) % 2 == 0 ? 2 : i - 1;
            bones[i] = model.Joint($"Bone {i}", above < 0 ? shoulder : bones[above], above < 0 ? at[i] : at[i] - at[above]);
        }
        skin.bones = bones;
        var arm = new WoodsTrunkGrip { Bones = bones, Elbow = WoodsTrunkShape.Elbow - WoodsTrunkShape.Shoulder, Wrist = WoodsTrunkShape.Wrist - WoodsTrunkShape.Shoulder };
        arm.Reach(Vector3.forward, 0f, 0f);
        return (shoulder, arm);
    }
}
