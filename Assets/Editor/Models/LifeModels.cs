using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Small life: the rat on its bones, the hole it lives in, a moth and a spider on her thread.
public static class LifeModels
{
    public const string RatName = "Rat";
    const string Others = "Small life";
    static readonly Paint Fur = Paint.Of("#8c7a67", 0.2f, 0f, 0.05f), Skin = Paint.Of("#a5776b", 0.3f, 0f, 0.05f), Eye = Paint.Of("#c8752e", 0.95f, 0f, 0.9f), Black = Paint.Of("#020202", 0f), Raw = Paint.Of("#4a4238", 0.05f),
        Bread = Paint.Of("#a5814c", 0.1f), Wing = Paint.Of("#8d8068", 0.1f), Husk = Paint.Of("#4d4335", 0.15f), Chitin = Paint.Of("#1c1613", 0.45f), Silk = Paint.Of("#b9b6ac", 0.5f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Parts/Small life")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make()
    {
        GameObject rat = MakeRat();
        var model = new Model(Others);
        model.Living("Moth", null, Moth(), Moth());
        model.Living("Spider", null, Spider(), Spider());
        model.Living("Legs", null, Legs(), Legs());
        model.Living("Thread", null, Thread(), Thread());
        GameObject others = model.Save();
        int Triangles(Mesh mesh) => (int)mesh.GetIndexCount(0) / 3;
        return $"rat {Triangles(rat.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh)} triangles, " + string.Join(", ", others.GetComponentsInChildren<MeshFilter>().Select(f => $"{f.name} {Triangles(f.sharedMesh)}"));
    }

    public static Mesh MeshOf(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{Others}.prefab").GetComponentsInChildren<MeshFilter>().First(f => f.name == name).sharedMesh;

    // ---- The rat

    static GameObject MakeRat()
    {
        var model = new Model(RatName);
        Sculpt sculpt = RatShape();
        Transform skin = model.Living("Skin", null, sculpt, sculpt);
        Mesh mesh = skin.GetComponent<MeshFilter>().sharedMesh;
        Vector3[] rest = RatBody.Rest;
        mesh.boneWeights = Array.ConvertAll(mesh.vertices, WeightAt);
        mesh.bindposes = Array.ConvertAll(rest, r => Matrix4x4.Translate(-r));
        mesh.bounds = new Bounds(V(0f, 0.05f, -0.08f), V(0.5f, 0.4f, 0.7f));
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        GameObject root = model.Root;
        UnityEngine.Object.DestroyImmediate(skin.GetComponent<MeshRenderer>());
        UnityEngine.Object.DestroyImmediate(skin.GetComponent<MeshFilter>());
        Transform[] bones = rest.Select((r, i) => model.Joint($"Bone {i}", null, r)).ToArray();
        var look = skin.gameObject.AddComponent<SkinnedMeshRenderer>();
        (look.sharedMesh, look.sharedMaterial, look.bones, look.rootBone) = (mesh, Model.Clay(), bones, root.transform);
        (look.localBounds, look.shadowCastingMode, look.updateWhenOffscreen, look.quality) = (mesh.bounds, UnityEngine.Rendering.ShadowCastingMode.Off, false, SkinQuality.Bone2);
        var crumb = new Sculpt();
        crumb.Box(Bread, Vector3.zero, V(0.013f, 0.007f, 0.009f), 0.004f, Quaternion.Euler(12f, 20f, 8f), 1);
        crumb.Box(Bread.Times(0.55f), V(0.002f, 0.004f, 0f), V(0.012f, 0.005f, 0.008f), 0.003f, Quaternion.Euler(5f, 10f, 14f), 1);
        Transform piece = model.Part("Crumb", bones[4], V(0f, -0.017f, 0.004f), crumb);
        var body = root.AddComponent<RatBody>();
        root = model.Root;
        (body.Skin, body.Crumb, body.Bones) = (look, piece.GetComponent<MeshRenderer>(), bones);
        return model.Save();
    }

    static Sculpt RatShape()
    {
        Vector3[] rest = RatBody.Rest;
        var s = new Sculpt();
        var body = new Volume();
        body.Ball(V(0f, 0.045f, -0.002f), V(0.025f, 0.028f, 0.044f), 0.02f);
        body.Ball(V(0f, 0.045f, -0.052f), V(0.032f, 0.034f, 0.05f), 0.02f);
        body.Ball(V(0f, 0.045f, -0.096f), V(0.034f, 0.037f, 0.042f), 0.02f);
        body.Limb(V(0f, 0.05f, 0.025f), V(0f, 0.053f, 0.05f), 0.022f, 0.021f, 0.015f);
        // A long wedge of a head, thick at the cheeks.
        body.Limb(V(0f, 0.053f, 0.052f), V(0f, 0.043f, 0.092f), 0.0195f, 0.0068f, 0.012f);
        for (int side = -1; side <= 1; side += 2)
        {
            body.Ball(V(side * 0.01f, 0.047f, 0.06f), V(0.009f, 0.01f, 0.014f), 0.008f);
            body.Ball(V(side * 0.027f, 0.034f, -0.092f), V(0.014f, 0.022f, 0.026f), 0.01f);
            body.Ball(V(side * 0.019f, 0.032f, 0.01f), V(0.009f, 0.016f, 0.013f), 0.008f);
        }
        body.Skin(s, Fur, 0.0115f);
        s.Shade(0, (p, n, c) =>
        {
            // Pale below, dark along the back, wet and stuck together in streaks.
            float back = Mathf.SmoothStep(0f, 1f, (n.y + 0.55f) / 1.3f), streak = Mathf.PerlinNoise(p.z * 70f + p.x * 20f + 9f, Mathf.Atan2(p.x, p.y - 0.03f) * 9f + 9f);
            Color fur = Color.Lerp(c * 1.35f, c * 0.5f, back) * (0.72f + 0.56f * streak);
            return p.z > 0.086f ? Color.Lerp(fur, Skin.Color, Mathf.InverseLerp(0.086f, 0.096f, p.z)) : fur;
        });
        for (int side = -1; side <= 1; side += 2)
        {
            // Ears like thin saucers, open to the front and the side.
            Quaternion open = Quaternion.Euler(-14f, side * 38f, -side * 16f);
            Vector3 ear = V(side * 0.0165f, 0.075f, 0.04f);
            s.Sheet(Skin, (a, b) => (ear + open * V(Mathf.Cos(b * 2f * Mathf.PI) * 0.0125f * a, Mathf.Sin(b * 2f * Mathf.PI) * 0.0145f * a, 0.004f * a * a), open * Vector3.forward), 3, 11);
            s.Sheet(Fur.Times(0.6f), (a, b) => (ear + open * V(Mathf.Cos(b * 2f * Mathf.PI) * 0.0125f * a, Mathf.Sin(b * 2f * Mathf.PI) * 0.0145f * a, 0.004f * a * a - 0.0012f), open * Vector3.back), 3, 11);
            s.Lathe(Eye, V(side * 0.0142f, 0.0565f, 0.0665f), V(side, 0.35f, 0.35f), 8, V2(0.0042f, -0.002f), V2(0.0042f, 0.0004f), V2(0.003f, 0.0026f), V2(0.0001f, 0.0034f));
            for (int k = 0; k < 3; k++)
                s.Beam(Fur.Times(1.6f), V(side * 0.006f, 0.043f + k * 0.002f, 0.087f), V(side * (0.032f + 0.004f * k), 0.036f + k * 0.009f, 0.084f - k * 0.004f), 0.00035f, 0.00035f);
        }
        var tail = new List<Vector3> { V(0f, 0.04f, -0.115f) };
        for (int i = 0; i < RatBody.Tail; i++) tail.Add(rest[5 + i]);
        // Twice as many points, so that it bends round.
        for (int i = tail.Count - 1; i > 0; i--) tail.Insert(i, (tail[i] + tail[i - 1]) / 2f);
        s.Tube(Skin.Times(0.7f), tail, t => Mathf.Lerp(0.0062f, 0.0016f, Mathf.Pow(t, 0.8f)), 7);
        for (int i = 0; i < RatBody.Feet; i++)
        {
            Vector3 top = rest[11 + i * 2], foot = rest[12 + i * 2];
            bool isFront = i < 2;
            s.Tube(Fur.Times(0.7f), new[] { top, Vector3.Lerp(top, foot, 0.55f) + V(0f, 0f, isFront ? -0.004f : -0.008f), foot + V(0f, 0.006f, 0f) }, t => Mathf.Lerp(isFront ? 0.0075f : 0.011f, 0.0036f, t), 6);
            // Pink toes, long behind.
            for (int toe = -1; toe <= 1; toe++) s.Tube(Skin, new[] { foot + V(0f, 0.005f, -0.002f), foot + V(toe * 0.0035f, 0.0028f, isFront ? 0.007f : 0.012f), foot + V(toe * 0.0055f, 0.0014f, isFront ? 0.013f : 0.02f) }, t => Mathf.Lerp(0.0028f, 0.0011f, t), 4);
        }
        return s;
    }

    static Vector2 V2(float x, float y) => new Vector2(x, y);

    // Every point hangs on at most two bones: along the back, along the tail, or from hip to toe.
    static BoneWeight WeightAt(Vector3 p)
    {
        Vector3[] rest = RatBody.Rest;
        BoneWeight Two(int a, int b, float part) => new BoneWeight { boneIndex0 = a, weight0 = 1f - part, boneIndex1 = b, weight1 = part };
        for (int i = 0; i < RatBody.Feet; i++)
        {
            int leg = 11 + i * 2;
            Vector3 top = rest[leg], foot = rest[leg + 1];
            if (p.x * top.x <= 0f || Mathf.Abs(p.z - Mathf.Lerp(foot.z, top.z, p.y / top.y)) > 0.024f) continue;
            if (p.y < 0.0075f) return Two(leg + 1, leg, 0f);
            if (p.y < 0.017f) return Two(leg + 1, leg, Mathf.InverseLerp(0.0075f, 0.017f, p.y));
            // The thigh goes along with the leg, higher up it is the body.
            if (Mathf.Abs(p.x) > 0.012f && p.y < 0.034f) return Two(leg, i < 2 ? 0 : 2, Mathf.InverseLerp(0.019f, 0.034f, p.y));
        }
        if (p.z < -0.128f && Mathf.Abs(p.x) < 0.0075f && p.y < 0.045f)
        {
            for (int i = 0; i < RatBody.Tail - 1; i++) if (p.z > rest[6 + i].z) return Two(5 + i, 6 + i, Mathf.Clamp01(Mathf.InverseLerp(rest[5 + i].z, rest[6 + i].z, p.z)));
            return Two(5 + RatBody.Tail - 1, 0, 0f);
        }
        if (p.z > 0.082f) return Two(3, 4, Mathf.InverseLerp(0.082f, 0.09f, p.z));
        if (p.z > 0.036f) return Two(3, 0, 0f);
        if (p.z > 0.012f) return Two(0, 3, Mathf.InverseLerp(0.012f, 0.036f, p.z));
        if (p.z > rest[1].z) return Two(1, 0, Mathf.InverseLerp(rest[1].z, 0f, p.z));
        return Two(2, 1, Mathf.InverseLerp(rest[2].z, rest[1].z, p.z));
    }

    // ---- The holes of a room

    public static Sculpt Holes(LifePlaces.Hole[] holes)
    {
        var s = new Sculpt();
        var chance = new System.Random(7);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
        foreach (LifePlaces.Hole hole in holes)
        {
            Vector3 right = Vector3.Cross(Vector3.up, hole.In);
            float wide = R(0.058f, 0.07f), high = R(0.105f, 0.13f), lean = R(-0.012f, 0.012f);
            const int Around = 13;
            var edge = new Vector3[Around];
            for (int i = 0; i < Around; i++)
            {
                float turn = Mathf.PI * i / (Around - 1f), size = i == 0 || i == Around - 1 ? 1f : R(0.86f, 1.12f);
                edge[i] = right * (-Mathf.Cos(turn) * wide * size + lean * Mathf.Sin(turn)) + Vector3.up * (Mathf.Pow(Mathf.Max(0f, Mathf.Sin(turn)), 0.75f) * high * size);
            }
            Vector3 At(Vector3 place, float into) => hole.Mouth + place + hole.In * into;
            int middle = s.Add(At(Vector3.up * high * 0.35f, 0.001f), -hole.In, Black), first = s.Count;
            foreach (Vector3 place in edge) s.Add(At(place, 0.001f), -hole.In, Black);
            for (int i = 0; i < Around - 1; i++) s.Triangle(middle, first + i, first + i + 1);
            // Gnawed away around it: raw, and dark with grease where they squeeze through.
            int inner = s.Count;
            for (int i = 0; i < Around; i++) s.Add(At(edge[i], 0f), (-hole.In + (edge[i] - Vector3.up * high * 0.4f).normalized * -0.7f).normalized, Raw.Times(0.25f));
            int ridge = s.Count;
            for (int i = 0; i < Around; i++) s.Add(At(edge[i] * R(1.08f, 1.16f), -0.004f), -hole.In, Raw.Times(R(0.6f, 1.1f)));
            int outer = s.Count;
            for (int i = 0; i < Around; i++) s.Add(At(edge[i] * R(1.25f, 1.6f), 0.008f), (-hole.In + edge[i].normalized * 0.8f).normalized, Raw.Times(R(0.4f, 0.7f)));
            for (int i = 0; i < Around - 1; i++)
                foreach ((int a, int b) in new[] { (inner, ridge), (ridge, outer) })
                {
                    s.Triangle(a + i, b + i, b + i + 1);
                    s.Triangle(a + i, b + i + 1, a + i + 1);
                }
            // What came out of it.
            for (int k = 0; k < 7; k++)
            {
                float size = R(0.003f, 0.008f);
                s.Box(Raw.Times(R(0.5f, 1.2f)), At(right * R(-0.09f, 0.09f), -R(0.012f, 0.07f)) + Vector3.up * size * 0.5f, V(size, size * 0.7f, size * 0.8f), size * 0.3f, Quaternion.Euler(R(-20f, 20f), R(0f, 180f), 0f), 1);
            }
        }
        return s;
    }

    // ---- Moth, spider, thread

    // Wings up; Moths flattens it and turns it inside out to let them beat.
    static Sculpt Moth()
    {
        var s = new Sculpt();
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 normal = V(-side * 0.8f, 0.6f, 0f);
            int root = s.Add(V(0f, 0f, 0.004f), normal, Wing.Times(0.6f)), tip = s.Add(V(side * 0.017f, 0.013f, 0.009f), normal, Wing), edge = s.Add(V(side * 0.0155f, 0.011f, -0.004f), normal, Wing.Times(0.75f)), notch = s.Add(V(side * 0.008f, 0.006f, -0.005f), normal, Wing.Times(0.55f)), low = s.Add(V(side * 0.009f, 0.006f, -0.013f), normal, Wing.Times(0.85f)), back = s.Add(V(0f, 0f, -0.006f), normal, Wing.Times(0.5f));
            s.BothSides(root, tip, edge);
            s.BothSides(root, edge, notch);
            s.BothSides(root, notch, back);
            s.BothSides(back, notch, low);
        }
        s.Tube(Husk, new[] { V(0f, 0f, 0.007f), V(0f, 0f, 0f), V(0f, 0f, -0.011f) }, t => Mathf.Lerp(0.0021f, 0.0011f, t), 5);
        return s;
    }

    // Head down, the thread at her back end.
    static Sculpt Spider()
    {
        var s = new Sculpt();
        new Volume().Ball(V(0f, -0.011f, 0f), V(0.0105f, 0.014f, 0.0115f), 0.004f).Ball(V(0f, -0.029f, 0f), V(0.0068f, 0.0085f, 0.006f), 0.004f).Skin(s, Chitin, 0.005f);
        s.Shade(0, (p, n, c) => c * (0.7f + 0.9f * Mathf.PerlinNoise(p.y * 260f + 3f, Mathf.Abs(p.x) * 300f + 3f)));
        return s;
    }

    static Sculpt Legs()
    {
        var s = new Sculpt();
        for (int side = -1; side <= 1; side += 2)
            for (int k = 0; k < 4; k++)
            {
                float turn = (-55f + k * 36f) * Mathf.Deg2Rad, reach = k == 1 || k == 2 ? 0.03f : 0.037f;
                Vector3 way = V(side * Mathf.Cos(turn), 0f, Mathf.Sin(turn)), root = V(0f, -0.027f, 0f) + way * 0.004f;
                s.Tube(Chitin.Times(0.8f), new[] { root, root + way * reach * 0.5f + V(0f, 0.014f - 0.006f * k, 0f), root + way * reach + V(0f, 0.002f - 0.007f * k, 0f), root + way * reach * 0.95f + V(0f, -0.018f - 0.004f * k, 0f) }, t => Mathf.Lerp(0.0016f, 0.0006f, t), 4);
            }
        return s;
    }

    // A metre long, from her up.
    static Sculpt Thread()
    {
        var s = new Sculpt();
        s.Beam(Silk, Vector3.zero, Vector3.up, 0.0007f, 0.0007f);
        return s;
    }
}
