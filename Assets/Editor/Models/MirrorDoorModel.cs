using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;

// The door to the mirrored bedroom, only on the last night: a black throat with a mirror in it, eyes in its wood, and prisoners on both sides. It has grown over the arch of an ordinary doorway.
// Origin on the floor in the middle, at the front of that arch, +z towards whoever comes. MirrorDoor moves it.
public static class MirrorDoorModel
{
    public const string Name = "Mirror door";
    const int Drips = 4, Columns = 84, Rows = 16, Eyes = 24, Hands = 6, Teeth = 30, Veins = 14;
    // How far aside a cell is, and how deep in the wall behind the arch.
    const float Hinge = -0.84f, Glass = -0.07f, Aside = 1.95f, Deep = 0.17f;

    static readonly Paint
        Stone = Paint.Of("#6f6874", 0.3f).With(Pattern.Stone, "#453e4a", 0.55f), Throat = Paint.Of("#150c11", 0.58f).With(Pattern.Meat, "#07040a", 1f), Meat = Paint.Of("#6b1c20", 0.88f).With(Pattern.Meat, "#23060c", 1f),
        Mirror = Paint.Of("#07070a", 0.98f, 0.95f), Iron = Paint.Of("#2b2526", 0.45f, 0.5f).With(Pattern.Metal, "#3a1d10", 3f), White = Paint.Of("#c4b795", 0.95f), Finger = Paint.Of("#8b8078", 0.4f).With(Pattern.Skin, "#5d5150", 12f),
        Nail = Paint.Of("#3a2f24", 0.6f), Black = Paint.Of("#050406", 0.05f), Tar = Paint.Of("#0b0709", 0.6f);

    static readonly Vector3[]
        LeftSide = { V(-0.8f, 0f, 0f), V(-0.87f, 0.7f, 0f), V(-0.85f, 1.4f, 0f), V(-0.66f, 2.05f, 0f), V(-0.27f, 2.5f, 0f), V(0.1f, 2.86f, 0f) },
        RightSide = { V(0.1f, 2.86f, 0f), V(0.4f, 2.42f, 0f), V(0.74f, 1.95f, 0f), V(0.88f, 1.3f, 0f), V(0.83f, 0.6f, 0f), V(0.8f, 0f, 0f) };
    // From the wall over the lip into the throat: how far out from the opening, and how far to the front.
    static readonly Vector3[] Lip = { V(0.46f, -0.03f, 0f), V(0.42f, 0.1f, 0f), V(0.31f, 0.25f, 0f), V(0.16f, 0.27f, 0f), V(0.03f, 0.13f, 0f), V(-0.035f, 0f, 0f), V(0.02f, -0.14f, 0f) };

    // The arch in the stones around it, a little wider: what is between that and the lip is overgrown.
    static Vector3 Edge(float t)
    {
        Vector3 at = Arch(t), middle = V(0f, 1.6f, 0f), way = at - middle;
        if (way.y < 0f) return V(1.32f * Mathf.Sign(at.x), at.y, 0f);
        float far = 1f;
        while (Mathf.Abs(way.x * far) < 1.32f && middle.y + way.y * far < Shared.ArchHeight(way.x * far, 0.06f)) far += 0.01f;
        return middle + way * far;
    }

    static string File => $"{Model.Folder}/{Name} meshes.asset";
    static float Own(int i, int what) => Mathf.Clamp01((Flesh.Noise(V(i * 7.31f, what * 3.77f, 21.5f), 1f) - 0.15f) * 1.4f);

    // The edge of the opening, from its left foot over the crooked point to its right foot.
    static Vector3 Arch(float t) => t < 0.5f ? Flesh.Bent(LeftSide, t * 2f) : Flesh.Bent(RightSide, t * 2f - 1f);

    static Vector3 Outward(float t)
    {
        Vector3 way = Arch(Mathf.Min(1f, t + 0.004f)) - Arch(Mathf.Max(0f, t - 0.004f));
        return Vector3.Lerp(V(-way.y, way.x, 0f).normalized, Vector3.up, Flesh.Bell(t - 0.5f, 0.045f)).normalized;
    }

    static float Rib(float t) => Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 58f + 1.5f * Mathf.Sin(t * 17f)), 2f);

    // A place on the lip: along it, and from the wall into the throat.
    static Vector3 On(float t, float r)
    {
        Vector3 lip = Flesh.Bent(Lip, r), at = Arch(t) + Outward(t) * (lip.x * (0.88f + 0.3f * Flesh.Noise(V(t * 9f, 0f, 4f), 1f))) + V(0f, 0f, lip.y);
        float swell = Mathf.Sin(r * Mathf.PI) * (0.11f * Rib(t) + 0.06f * (Flesh.Noise(at, 5f) - 0.5f) + 0.03f * (Flesh.Noise(at, 17f) - 0.5f));
        return at + (Outward(t) * Mathf.Cos(r * 3f) + Vector3.forward * Mathf.Sin(r * 3f)) * swell;
    }

    static Vector3 Up(float t, float r) => Vector3.Cross(On(t, r + 0.02f) - On(t, r - 0.02f), On(t + 0.004f, r) - On(t - 0.004f, r)).normalized;

    public static GameObject Build()
    {
        var model = new Model(Name);
        AssetDatabase.CreateAsset(new Mesh { name = Name }, File);
        var door = model.Root.AddComponent<MirrorDoor>();
        var eyes = Enumerable.Range(0, Eyes).Select(i =>
        {
            float t = Mathf.Lerp(0.03f, 0.97f, (i + 0.6f * Own(i, 1)) / Eyes), r = i % 3 == 0 ? 0.24f : i % 3 == 1 ? 0.5f : 0.37f;
            return (at: On(t, r), up: Up(t, r), size: Mathf.Lerp(0.03f, 0.075f, Own(i, 2) * Own(i, 3) * 1.6f));
        }).ToArray();

        Part(model, "Frame", null, Vector3.zero, Frame(eyes), 0.3f);
        Part(model, "Back", null, Vector3.zero, Back(), 1f, Vector3.back);
        door.Cells = Sides.Select(side => Part(model, "Cell", null, V(side * Aside, 0f, 0f), Cell(), 1f)).ToArray();
        door.Leaf = Part(model, "Leaf", null, V(Hinge, 0f, Glass), Leaf(), 1f, Vector3.zero);
        door.Behind = model.Joint("Behind you", door.Leaf, V(-Hinge, 0f, 0.004f));
        Mesh shade = new Mesh { name = "Behind you", vertices = new[] { V(-0.42f, 0.75f, 0f), V(0.42f, 0.75f, 0f), V(0.42f, 2.15f, 0f), V(-0.42f, 2.15f, 0f) }, uv = new[] { P(0f, 0f), P(1f, 0f), P(1f, 1f), P(0f, 1f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
        AssetDatabase.AddObjectToAsset(shade, File);
        door.Behind.gameObject.AddComponent<MeshFilter>().sharedMesh = shade;
        door.Behind.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Glow("Behind you", Shade());
        door.Self = model.Joint("Yourself", door.Leaf, V(-Hinge, 0f, 0.003f));
        Mesh self = new Mesh { name = "Yourself", vertices = new[] { V(-0.5f, -0.5f, 0f), V(0.5f, -0.5f, 0f), V(0.5f, 0.5f, 0f), V(-0.5f, 0.5f, 0f) }, uv = shade.uv, triangles = shade.triangles };
        AssetDatabase.AddObjectToAsset(self, File);
        door.Self.gameObject.AddComponent<MeshFilter>().sharedMesh = self;
        door.Self.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Glow("Yourself", null);
        door.Held = Enumerable.Range(0, 3).Select(i => Part(model, "Flesh", null, HingeAt(i), Growth(i, false), 0.12f)).ToArray();
        door.Torn = Enumerable.Range(0, 3).Select(i => Part(model, "Flesh of the leaf", door.Leaf, HingeAt(i) - V(Hinge, 0f, Glass), Growth(i, true), 0.15f)).ToArray();
        Living(model, door, eyes);

        door.Slime = new GluttonSlime { Threads = 0, Drools = Drips };
        door.Slime.Thick = Enumerable.Range(0, Drips).Select(i => Mathf.Lerp(0.008f, 0.02f, Own(i, 41))).ToArray();
        door.Slime.Far = Enumerable.Range(0, Drips).Select(i => Mathf.Lerp(0.15f, 0.6f, Own(i, 42))).ToArray();
        // Out of the throat, under the edge and then down.
        door.Runs = Enumerable.Range(0, Drips).SelectMany(i => Enumerable.Range(0, GluttonSlime.Skin).Select(k =>
        {
            float t = Mathf.Lerp(0.3f, 0.7f, (i + 0.8f * Own(i, 43)) / Drips), r = Mathf.Lerp(0.66f, 0.8f, k / (GluttonSlime.Skin - 1f));
            return On(t, r) + Up(t, r) * 0.004f;
        })).ToArray();
        Mesh slime = Glutton.Tubes(door.Slime.Tubes).ToMesh("Slime");
        slime.bounds = new Bounds(V(0f, 1.4f, 0f), V(2.4f, 3.2f, 1f));
        AssetDatabase.AddObjectToAsset(slime, File);
        Transform strings = model.Joint("Slime", null, Vector3.zero);
        strings.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        door.Slime.Filter = strings.gameObject.AddComponent<MeshFilter>();
        door.Slime.Filter.sharedMesh = slime;
        return model.Save();
    }

    static Transform Part(Model model, string name, Transform parent, Vector3 place, Sculpt s, float worth, Vector3? front = null)
    {
        Transform joint = model.Joint(name, parent, place);
        s.WithoutUnseen(front ?? Vector3.forward);
        Sculpt.Lighten(worth, s);
        Mesh mesh = s.ToMesh(name);
        MeshUtility.Optimize(mesh);
        Slim.Levels(mesh, worth);
        AssetDatabase.AddObjectToAsset(mesh, File);
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        return joint;
    }

    // ---- What stands still

    // A hole in the wall with a thick edge, and iron before it.
    static Sculpt Cell()
    {
        var s = new Sculpt();
        const float half = 0.26f, low = 0.52f, high = 2.28f, thick = 0.05f;
        float middle = (low + high) / 2f, tall = (high - low) / 2f;
        LootModels.Block(s, Black, V(0f, middle, -Deep + 0.01f), V(half, tall, 0.005f));
        foreach (float side in Sides)
        {
            LootModels.Block(s, Stone, V(side * (half + thick), middle, -Deep / 2f), V(thick, tall + 2f * thick, Deep / 2f), Quaternion.Euler(0f, 0f, side * 1.2f));
            LootModels.Block(s, Stone, V(0f, middle + side * (tall + thick), -Deep / 2f), V(half, thick, Deep / 2f));
        }
        s.Shade(0, (p, n, now) => now * (0.35f + 0.5f * Flesh.Noise(p, 7f)));
        foreach (float x in new[] { -0.15f, 0f, 0.15f }) Rod(s, Iron, 0.019f, 5, V(x, low, -0.03f), V(x, high, -0.03f));
        foreach (float y in new[] { 0.82f, 1.98f }) LootModels.Block(s, Iron, V(0f, y, -0.025f), V(half, 0.025f, 0.012f));
        return s;
    }

    // For whoever is through and looks back.
    static Sculpt Back()
    {
        var s = new Sculpt();
        s.Sheet(Throat, (r, c) => (Vector3.Lerp(Arch(c), Edge(c), r) + V(0f, 0f, -0.1f), Vector3.back), 2, 40);
        return s;
    }

    static Sculpt Frame((Vector3 at, Vector3 up, float size)[] eyes)
    {
        var s = new Sculpt();
        // The stones between the lip and the arch, overgrown.
        s.Sheet(Throat, (r, c) => (Vector3.Lerp(Arch(c) + Outward(c) * 0.12f, Edge(c), r) + V(0f, 0f, 0.012f), Vector3.forward), 2, 40);
        s.Hide(Throat, Rows, Columns, (r, c) => On(c, r), (p, n, r, c) =>
        {
            Color now = Color.Lerp(Throat.Color, Flesh.Of("#38222a"), Rib(c) * Mathf.Sin(r * Mathf.PI));
            now = Color.Lerp(now, Flesh.Of("#5e0f14"), 0.9f * Flesh.Step(0.55f, 0.85f, r + 0.25f * (Flesh.Noise(p, 9f) - 0.5f)));
            return now * (0.65f + 0.7f * Flesh.Noise(p, 13f));
        });
        // Sockets, swollen around every eye.
        foreach ((Vector3 at, Vector3 up, float size) in eyes)
        {
            Vector3 x = Vector3.Cross(Vector3.up, up).normalized, y = Vector3.Cross(up, x);
            Rod(s, Meat, Circle(at + up * size * 0.28f, x * size * 1.12f, y * size * 0.98f, 7), t => size * (0.3f + 0.09f * Mathf.Sin(t * 31f)), 3);
        }
        // Teeth of the throat, all the way around and never the same.
        for (int i = 0; i < Teeth; i++)
        {
            float t = (i + 0.7f * Own(i, 11)) / Teeth, length = Mathf.Lerp(0.05f, 0.2f, Own(i, 12) * Own(i, 13) * 1.6f);
            if (Arch(t).y < 0.12f) continue;
            Vector3 root = On(t, 0.72f), way = (-Outward(t) + V(0f, -0.25f, 0.35f + 0.5f * Own(i, 14))).normalized;
            int first = s.Count;
            Rod(s, Bone, new[] { root - way * 0.03f, root + way * length * 0.5f + V(0f, 0f, 0.012f), root + way * length }, k => 0.02f * (1.05f - k), 3);
            s.Shade(first, (p, n, now) => Color.Lerp(now * 0.75f, Flesh.Of("#2c0a0a"), 0.9f * Flesh.Step(0.06f, 0f, (p - root).magnitude)));
        }
        // Black veins from the door into the stones.
        for (int i = 0; i < Veins; i++)
        {
            float t = (i + 0.8f * Own(i, 15)) / Veins;
            Vector3 at = On(t, 0.12f), way = Outward(t);
            var path = new List<Vector3> { V(at.x, at.y, 0.05f) - way * 0.05f };
            for (int k = 0; k < 7; k++)
            {
                way = Quaternion.Euler(0f, 0f, 70f * (Own(i * 9 + k, 16) - 0.5f)) * way;
                Vector3 next = path[k] + way * Mathf.Lerp(0.05f, 0.11f, Own(i * 9 + k, 17));
                path.Add(V(next.x, Mathf.Clamp(next.y, 0.02f, 3.55f), 0.014f));
            }
            Rod(s, Throat, path, k => 0.026f * (1f - 0.9f * k), 3);
        }
        LootGore.Spill(s, Tar, V(0.1f, 0f, 0.4f), 0.75f, 4);
        return s;
    }

    static Sculpt Leaf()
    {
        var s = new Sculpt();
        Vector3 off = V(Hinge, 0f, Glass), middle = V(0f, 1.25f, 0f);
        // Black from behind.
        foreach (float side in Sides) s.Sheet(side > 0f ? Mirror : Throat, (r, c) =>
        {
            // Along the floor as well.
            Vector3 edge = c <= 40f / 48f ? Arch(Mathf.Min(1f, c * 1.2f)) + Outward(Mathf.Min(1f, c * 1.2f)) * 0.01f : Vector3.Lerp(Arch(1f) + Outward(1f) * 0.01f, Arch(0f) + Outward(0f) * 0.01f, (c - 40f / 48f) * 6f);
            return (Vector3.Lerp(middle, V(edge.x, edge.y, 0f), r) + V(0f, 0f, Glass + (side < 0f ? -0.012f : 0f)) - off, Vector3.forward * side);
        }, 2, 49);
        return s;
    }

    // Adds its own light to the black glass, so what is black in it is not there.
    static Material Glow(string name, Texture2D picture)
    {
        string path = $"{Model.Folder}/{name}.mat";
        var glow = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (glow == null) AssetDatabase.CreateAsset(glow = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")), path);
        glow.mainTexture = picture;
        glow.SetFloat("_Surface", 1f);
        glow.SetFloat("_Blend", 2f);
        glow.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        glow.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        glow.SetFloat("_ZWrite", 0f);
        glow.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glow.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(glow);
        return glow;
    }

    // Who stands behind you in the glass: a face that is too long with a mouth that hangs open, and one hand that already reaches for your shoulder.
    static Texture2D Shade()
    {
        const int wide = 96, high = 160;
        var picture = new Texture2D(wide, high, TextureFormat.RGB24, true) { name = "Behind you", wrapMode = TextureWrapMode.Clamp };
        picture.SetPixels(Enumerable.Range(0, wide * high).Select(i => Shade(V(Mathf.Lerp(-0.42f, 0.42f, i % wide / (wide - 1f)), Mathf.Lerp(0.75f, 2.15f, i / wide / (high - 1f)), 0f))).ToArray());
        picture.Apply();
        AssetDatabase.AddObjectToAsset(picture, File);
        return picture;
    }

    static Color Shade(Vector3 p)
    {
        float x = p.x + 0.012f * (Flesh.Noise(p, 9f) - 0.5f), y = p.y, side = Mathf.Abs(x);
        float skull = new Vector2(x / 0.125f, (y - 1.88f) / 0.16f).magnitude, jaw = new Vector2(x / 0.085f, (y - 1.72f) / 0.21f).magnitude, face = Flesh.Step(1.08f, 0.6f, Mathf.Min(skull, jaw));
        float brow = 1f - 0.45f * Flesh.Bell(new Vector2(side - 0.05f, (y - 1.9f) * 1.6f).magnitude, 0.05f), cheek = 1f - 0.6f * Flesh.Bell(new Vector2(side - 0.075f, (y - 1.7f) * 0.6f).magnitude, 0.035f);
        float eyes = Flesh.Bell(new Vector2(side - 0.05f, (y - 1.875f) * 0.85f).magnitude, 0.036f), mouth = Flesh.Bell(new Vector2(x, (y - 1.66f) * 0.36f).magnitude, 0.03f), nose = Flesh.Bell(new Vector2(side - 0.012f, y - 1.79f).magnitude, 0.011f);
        float shoulders = Flesh.Step(0.34f, 0.2f, side + 0.9f * Mathf.Max(0f, y - 1.38f)) * Flesh.Step(1.56f, 1.42f, y) * Flesh.Step(0.78f, 1.4f, y);
        Color all = Flesh.Of("#8d958c") * (0.5f * face * brow * cheek) + Flesh.Of("#30363a") * (0.35f * shoulders * (0.5f + Flesh.Noise(V(p.x * 3f, p.y * 0.6f, 0f), 6f)));
        // Long fingers over his chest, towards you.
        for (int i = 0; i < 4; i++)
        {
            float t = Mathf.InverseLerp(1.36f, 1.04f, y), middle = 0.13f + 0.035f * i + 0.05f * t * (i - 1.5f);
            all += Flesh.Of("#8d958c") * (0.42f * Flesh.Bell(x - middle, 0.0125f) * Flesh.Step(0f, 0.12f, t) * Flesh.Step(1f, 0.85f, t + 0.06f * Mathf.Abs(i - 1.4f)));
        }
        all *= 1f - Mathf.Clamp01(1.25f * eyes + 1.25f * mouth + 0.8f * nose);
        all += Flesh.Of("#d0301a") * (0.8f * Flesh.Bell(new Vector2(side - 0.05f, y - 1.875f).magnitude, 0.0085f));
        // Dark at the edge of the picture.
        return (all * Flesh.Step(0.42f, 0.36f, Mathf.Abs(p.x))).gamma;
    }

    // ---- What holds it shut

    static Vector3 HingeAt(int i) => V(new[] { -0.84f, -0.86f, -0.68f }[i], new[] { 0.42f, 1.2f, 1.98f }[i], Glass + 0.03f);

    // Meat that has grown over a hinge, with strings over the glass: the half that stays, and the half that goes along with the leaf.
    static Sculpt Growth(int which, bool isLeaf)
    {
        var v = new Volume();
        int seed = which * 20 + (isLeaf ? 200 : 100);
        float way = isLeaf ? 1f : -1f;
        v.Ball(V(way * 0.03f, 0f, 0.02f), V(0.1f, 0.16f, 0.06f), 0.04f);
        for (int i = 0; i < 7; i++) v.Ball(V(way * 0.09f * Own(seed + i, 21), 0.3f * (Own(seed + i, 22) - 0.5f), 0.02f + 0.03f * Own(seed + i, 23)), Vector3.one * Mathf.Lerp(0.03f, 0.075f, Own(seed + i, 24)), 0.03f);
        for (int i = 0; i < 6; i++)
        {
            Vector3 at = V(way * 0.05f, 0.22f * (Own(seed + i, 25) - 0.5f), 0.015f), to = V(way, 1.5f * (Own(seed + i, 26) - 0.5f), 0f).normalized;
            for (int k = 0; k < 5; k++)
            {
                Vector3 next = at + to * (isLeaf ? 0.12f : 0.045f);
                next.z = isLeaf ? 0f : at.z + 0.035f;
                v.Limb(at, next, 0.026f - 0.003f * k, 0.023f - 0.003f * k, 0.012f);
                (at, to) = (next, Quaternion.Euler(0f, 0f, 60f * (Own(seed + i * 7 + k, 27) - 0.5f)) * to);
            }
        }
        var s = new Sculpt();
        v.Fold(p => 0.012f * Flesh.Noise(p + V(which, 0f, 0f), 17f)).Skin(s, Meat, 0.02f);
        s.Shade(0, (p, n, now) => Color.Lerp(Color.Lerp(now, Flesh.Of("#a5605a"), 0.6f * Flesh.Step(0.5f, 0.7f, Flesh.Noise(p, 15f))), Flesh.Of("#2c0a18"), 0.8f * Flesh.Step(0.1f, 0.45f, p.magnitude)));
        return s;
    }

    // ---- What lives: eyes, lids and hands in one skin, each with a bone of its own

    static void Living(Model model, MirrorDoor door, (Vector3 at, Vector3 up, float size)[] eyes)
    {
        var s = new Sculpt();
        var bones = new List<Transform>();
        var weights = new List<BoneWeight>();
        Transform Bone(string name, Vector3 at, Quaternion turn, Action make)
        {
            Transform bone = model.Joint(name, null, at, turn);
            int first = s.Count;
            make();
            s.Move(first, at, turn, 1f);
            for (int i = first; i < s.Count; i++) weights.Add(new BoneWeight { boneIndex0 = bones.Count, weight0 = 1f });
            bones.Add(bone);
            return bone;
        }
        door.Eyes = eyes.Select((e, i) => Bone("Eye", e.at + e.up * e.size * 0.1f, Quaternion.LookRotation(e.up), () => Ball(s, e.size, i))).ToArray();
        door.Lids = eyes.Select(e => Bone("Lid", e.at + e.up * e.size * 0.1f, Quaternion.LookRotation(e.up), () => Lid(s, e.size * 1.07f))).ToArray();
        door.Hands = Enumerable.Range(0, Hands).Select(i =>
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 at = V(side * Aside + 0.15f * new[] { -1, 1, 0, -1, 1, 0, 1 }[i], new[] { 1.62f, 1.75f, 1.28f, 1.42f, 0.98f, 1.08f, 1.32f }[i], -0.03f);
            return Bone("Hand", at, Quaternion.Euler(0f, 0f, 24f * (Own(i, 51) - 0.5f)), () => Hand(s, i));
        }).ToArray();

        Mesh mesh = s.ToMesh("Living");
        mesh.boneWeights = weights.ToArray();
        mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * model.Root.transform.localToWorldMatrix).ToArray();
        Slim.Levels(mesh, 30f);
        AssetDatabase.AddObjectToAsset(mesh, File);
        var look = model.Joint("Living", null, Vector3.zero).gameObject.AddComponent<SkinnedMeshRenderer>();
        (look.sharedMesh, look.sharedMaterial, look.bones, look.rootBone, look.quality) = (mesh, Model.Clay(), bones.ToArray(), look.transform, SkinQuality.Bone1);
        look.localBounds = new Bounds(V(0f, 1.6f, 0.1f), V(4.2f, 3.6f, 1f));
        door.Living = look;
    }

    static readonly float[] Rings = { 0f, 0.2f, 0.23f, 0.6f, 1.45f };

    static void Ball(Sculpt s, float size, int which)
    {
        Color iris = Flesh.Of(new[] { "#a3701a", "#7d8a90", "#8c1a12", "#5d6a2a" }[which % 4]);
        int first = s.Count;
        s.Sheet(White, (r, c) =>
        {
            float up = Rings[Mathf.RoundToInt(r * (Rings.Length - 1))], a = c * 2f * Mathf.PI;
            Vector3 n = V(Mathf.Sin(up) * Mathf.Cos(a), Mathf.Sin(up) * Mathf.Sin(a), Mathf.Cos(up));
            return (n * size * (1f + 0.07f * Flesh.Bell(up, 0.45f)), n);
        }, Rings.Length, 9);
        s.Shade(first, (p, n, now) =>
        {
            float up = Mathf.Acos(Mathf.Clamp(p.normalized.z, -1f, 1f));
            if (up < 0.21f) return Color.black;
            if (up < 0.58f) return iris * (up > 0.5f ? 0.35f : 0.7f + 0.6f * Flesh.Noise(p / size, 5f));
            return Color.Lerp(now, Flesh.Of("#7a1613"), 0.25f + 0.6f * Flesh.Step(0.9f, 1.5f, up + 0.6f * (Flesh.Noise(p / size + V(which, 0f, 0f), 4f) - 0.5f)));
        });
    }

    // Open above the eye; forward over it to shut.
    static void Lid(Sculpt s, float size) => s.Hide(Meat, 3, 5, (r, c) =>
    {
        float up = Mathf.Lerp(48f, 160f, r) * Mathf.Deg2Rad, aside = Mathf.Lerp(-88f, 88f, c) * Mathf.Deg2Rad;
        return size * V(Mathf.Sin(aside), Mathf.Cos(aside) * Mathf.Sin(up), Mathf.Cos(aside) * Mathf.Cos(up));
    }, (p, n, r, c) => Color.Lerp(Flesh.Of("#2a0a10"), Flesh.Of("#5d2a2e"), Flesh.Step(0f, 0.3f, r)), true);

    // Four fingers from behind around a bar, which is its middle.
    static void Hand(Sculpt s, int which)
    {
        float side = which % 3 == 0 ? -1f : 1f;
        for (int f = 0; f < 4; f++)
        {
            float y = 0.057f - 0.038f * f, reach = f == 3 ? 0.8f : 1f - 0.05f * Mathf.Abs(f - 1);
            Vector3[] path = { V(side * 0.075f, y, -0.16f), V(side * 0.07f, y, -0.05f), V(side * 0.05f, y + 0.002f, 0.028f), V(side * -0.012f, y - 0.004f, 0.046f * reach), V(side * -0.055f * reach, y - 0.012f, 0.018f) };
            int first = s.Count;
            Rod(s, Finger, path, t => 0.0145f + 0.0035f * (Flesh.Bell(t - 0.5f, 0.07f) + Flesh.Bell(t - 0.76f, 0.05f)) - 0.003f * t, 3);
            s.Shade(first, (p, n, now) => Color.Lerp(now * (0.7f + 0.5f * Flesh.Noise(p, 60f)), Flesh.Of("#2a1418"), 0.8f * Flesh.Step(0.02f, 0.06f, -side * p.x) + 0.5f * Flesh.Step(0.6f, 0.75f, Flesh.Noise(p + V(which, f, 0f), 25f))));
            Vector3 tip = path[4], way = (path[4] - path[3]).normalized, over = Vector3.Cross(way, Vector3.up).normalized;
            if (over.z < 0f) over = -over;
            Stroke(s, Nail, tip - way * 0.012f + over * 0.013f, tip + way * 0.022f + over * 0.006f, over, 0.008f);
        }
    }
}
