using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;

// A face that breaks out of the wall of the castle: no eyes, a mouth as wide as a child, and flesh that has grown into the stones. He opens for whoever feeds him enough.
// Origin on the floor under the wall, +z out of it. The face is GluttonFace, GluttonMouth moves it. Everything here is measured as if he were as high as a door, and then made Big times larger: his wall is the back of GluttonRoom.
public static class Glutton
{
    public const string Name = "Glutton";
    public const float Big = 1.75f;
    // Half of the wall and all of it; a little more than the room shows.
    const float Wide = GluttonRoom.Half / Big + 0.05f, High = (GluttonRoom.High + GluttonRoom.Deep) / Big + 0.05f;
    const int Threads = 14, Drools = 3, Roots = 17, Cracks = 9, CrackSteps = 15;

    public static readonly Paint Stone = Paint.Of("#857c88", 0.3f).With(Pattern.Stone, "#5a525f", 0.55f);
    static readonly Paint
        Root = Paint.Of("#6b2a35", 0.82f).With(Pattern.Meat, "#2a0a14", 1f),
        Bile = Paint.Of("#59640f", 0.7f), Blood = Paint.Of("#4c0508", 0.96f), Spit = Paint.Of("#8f8d3c", 0.95f);

    static string File => $"{Model.Folder}/{Name} meshes.asset";

    // From a place in GluttonRoom to one here, so that the stone goes on from the one into the other.
    public static Vector3 FromRoom(Vector3 p) => V(-p.x, p.y + GluttonRoom.Deep, GluttonRoom.Half - p.z) / Big;

    public static GameObject Build()
    {
        var model = new Model(Name);
        AssetDatabase.CreateAsset(new Mesh { name = Name }, File);
        Part(model, "Wall", Wall(), 0.5f);
        Part(model, "Puddle", Seen(Puddle(), Vector3.up), 1f);

        var face = new GluttonFace();
        Mesh skin = face.ToMesh("Face", 0.5f);
        AssetDatabase.AddObjectToAsset(skin, File);
        var look = model.Joint("Face", null, Vector3.zero).gameObject.AddComponent<SkinnedMeshRenderer>();
        (look.sharedMesh, look.sharedMaterial, look.localBounds) = (skin, Model.Clay(), new Bounds(V(0f, 1.4f, 0f), V(2f, 2.8f, 2f)));

        var mouth = look.transform.root.gameObject.AddComponent<GluttonMouth>();
        (mouth.Face, mouth.Roots, mouth.Ends) = (look, Part(model, "Roots", Seen(Grown(), Vector3.forward), 0.4f), face.Ends(Threads).Concat(face.Runs()).ToArray());
        const int all = Threads + Drools;
        mouth.Slime = new GluttonSlime { Threads = Threads, Drools = Drools };
        mouth.Slime.Thick = Enumerable.Range(0, all).Select(i => Mathf.Lerp(0.005f, i < Threads ? 0.018f : 0.024f, Own(i, 41))).ToArray();
        mouth.Slime.Far = Enumerable.Range(0, all).Select(i => i < Threads ? Mathf.Lerp(0.2f, 0.75f, Own(i, 42)) : Mathf.Lerp(0.08f, 0.3f, Own(i, 42))).ToArray();
        Mesh slime = Tubes(mouth.Slime.Tubes).ToMesh("Slime");
        slime.bounds = new Bounds(V(0f, 1f, 0.4f), V(2f, 2.4f, 2f));
        AssetDatabase.AddObjectToAsset(slime, File);
        Transform strings = model.Joint("Slime", null, Vector3.zero);
        strings.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        mouth.Slime.Filter = strings.gameObject.AddComponent<MeshFilter>();
        mouth.Slime.Filter.sharedMesh = slime;

        Light lamp = model.Joint("Glow", null, V(0f, 2.2f, 1.2f)).gameObject.AddComponent<Light>();
        (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, new Color(1f, 0.33f, 0.1f), 8f, 0f, LightShadows.None);
        mouth.Stone = new GluttonStone { Gullet = AsItIs(model, "Gullet", Gullet()), Cracks = AsItIs(model, "Cracks", Glowing(out float[] along)), Along = along, Lamp = lamp };
        mouth.transform.localScale = Vector3.one * Big;
        return model.Save();
    }

    // GluttonStone knows every point of it by its number.
    static MeshFilter AsItIs(Model model, string name, Sculpt s)
    {
        Transform joint = model.Joint(name, null, Vector3.zero);
        Mesh mesh = s.ToMesh(name);
        AssetDatabase.AddObjectToAsset(mesh, File);
        joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        var filter = joint.gameObject.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        return filter;
    }

    // Front is the side from which people see it.
    static Sculpt Seen(Sculpt s, Vector3 front)
    {
        s.WithoutUnseen(front);
        return s;
    }

    // Of the wall everything stays: from aside one looks into the hole, past his cheeks.
    static Transform Part(Model model, string name, Sculpt s, float worth)
    {
        Transform joint = model.Joint(name, null, Vector3.zero);
        Sculpt.Lighten(worth, s);
        Mesh mesh = s.ToMesh(name);
        MeshUtility.Optimize(mesh);
        Slim.Levels(mesh, worth);
        AssetDatabase.AddObjectToAsset(mesh, File);
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        return joint;
    }

    static float Own(int i, int what) => Flesh.Noise(V(i * 7.31f, what * 3.77f, 1.5f), 1f);

    // ---- The wall

    // 1 in the mortar between the blocks of the wall; which block it is comes with it.
    public static float Joint(Vector3 p, out int block)
    {
        const float high = 0.35f;
        int row = Mathf.FloorToInt(p.y / high);
        float wide = 0.5f + 0.16f * Own(row, 61), x = p.x / wide + 0.5f * (row & 1) + 0.3f * Own(row, 62) + 20f, side = Mathf.Abs(x - Mathf.Round(x)) * wide, up = Mathf.Abs(p.y / high - Mathf.Round(p.y / high)) * high;
        block = row * 50 + Mathf.FloorToInt(x);
        return 1f - Flesh.Step(0.008f, 0.024f, Mathf.Min(side, up) + 0.008f * (Flesh.Noise(p, 12f) - 0.5f));
    }

    // The stone without its hole: it swells up around him, as if he pushes.
    static Volume bare;
    static Volume Bare => bare ??= Swollen().Fold(Rough);
    static Volume Swollen() => new Volume().Block(V(0f, High / 2f - 0.05f, -0.12f), V(Wide, High / 2f + 0.05f, 0.13f), 0.03f, 0.03f).Ball(V(0f, 1.6f, -0.12f), V(1.2f, 1.65f, 0.36f), 0.18f);
    static float Rough(Vector3 p) => 0.009f * Flesh.Noise(p, 8f) + 0.007f * Flesh.Noise(p, 31f) + 0.03f * Flesh.Noise(p, 1.6f);

    // On the stone, seen from the front.
    static Vector3 On(Vector3 p)
    {
        p = V(Mathf.Clamp(p.x, 0.03f - Wide, Wide - 0.03f), Mathf.Min(p.y, High - 0.04f), 1f);
        return V(p.x, p.y, Bare.Touch(V(p.x, Mathf.Max(p.y, 0.03f), 1f), Vector3.back).z);
    }

    // The edge of the hole he lives in, and how far out of its middle a place is: 1 at that edge.
    static Vector3 Rim(float angle, float beyond) => V(Mathf.Cos(angle) * 0.72f * beyond, 1.45f + Mathf.Sin(angle) * (Mathf.Sin(angle) > 0f ? 1.42f : 1.13f) * beyond, 0f);
    public static float Out(Vector3 p) => new Vector2(p.x / 0.74f, (p.y - 1.45f) / (p.y > 1.45f ? 1.44f : 1.127f)).magnitude;

    static Sculpt Wall()
    {
        var v = Swollen();
        // He lives in it, and its edge leans towards him.
        v.CarveBall(V(0f, 1.6f, 0f), V(0.7f, 1.28f, 1.2f), 0.1f);
        // Broken edges around the hole, small and in heaps.
        for (int i = 0; i < 130; i++)
        {
            float angle = (i + Own(i, 6)) * 2f * Mathf.PI / 130f, beyond = 1.04f + 0.24f * Own(i, 1) * Own(i, 9), size = Mathf.Lerp(0.02f, 0.085f, Own(i, 2) * Own(i, 10) * 1.6f);
            Vector3 at = On(Rim(angle, beyond)) + V(0f, 0f, 0.05f * Own(i, 3) * (2f - beyond) - 0.03f);
            v.Block(at, V(size, size * 0.75f, size * 0.7f), size * 0.2f, 0.015f, Quaternion.Euler(70f * (Own(i, 4) - 0.5f), 70f * (Own(i, 5) - 0.5f), 360f * Own(i, 8)));
        }
        v.Fold(Rough);
        var s = new Sculpt();
        v.Skin(s, Stone, 0.026f);
        s.Shade(0, Rock);
        return s;
    }

    // Nine from him to the edge of the wall, and a thinner one out of each.
    static Vector3[] Crack(int i)
    {
        float main = (i % Cracks + 0.25f + 0.5f * Own(i % Cracks, 91)) * 2f * Mathf.PI / Cracks;
        bool isBranch = i >= Cracks;
        Vector3 at = isBranch ? Crack(i - Cracks)[CrackSteps / 3] : Rim(main, 1.02f);
        Vector3 way = V(Mathf.Cos(main), Mathf.Sin(main), 0f);
        if (isBranch) way = Quaternion.Euler(0f, 0f, Own(i, 95) > 0.5f ? 48f : -48f) * way;
        float pace = Mathf.Lerp(0.055f, 0.085f, Own(i, 93)) * (isBranch ? 0.6f : 1f);
        var path = new Vector3[CrackSteps];
        for (int k = 0; k < CrackSteps; k++)
        {
            path[k] = On(at);
            // Stone breaks straight for a while, and then a little aside.
            at += Quaternion.Euler(0f, 0f, 70f * (Own(i * 20 + k, 92) - 0.5f) + 60f * (Own(i * 20 + k / 4, 94) - 0.5f)) * way * (pace * (0.5f + Own(i * 20 + k, 96)));
        }
        return path;
    }

    // Lips of broken stone with a dark line deep between them, that is what glows. Along says how far from him that line is, from 0 to 1, and is below 0 for the stone.
    static Sculpt Glowing(out float[] along)
    {
        const int across = 5;
        var s = new Sculpt();
        var far = new System.Collections.Generic.List<float>();
        for (int i = 0; i < 2 * Cracks; i++)
        {
            Vector3[] path = Crack(i);
            for (int k = 0; k < CrackSteps; k++)
            {
                float t = k / (CrackSteps - 1f), thin = (1f - 0.75f * t) * (i < Cracks ? 1f : 0.6f);
                Vector3 way = path[Mathf.Min(k + 1, CrackSteps - 1)] - path[Mathf.Max(k - 1, 0)], aside = V(-way.y, way.x, 0f).normalized;
                for (int c = 0; c < across; c++)
                {
                    int side = c - 2;
                    float own = Own(i * 100 + k * 5 + c, 97);
                    Vector3 p = path[k] + aside * (side * (Mathf.Abs(side) == 1 ? 0.02f : 0.026f) * thin * (0.6f + 0.8f * own)) + V(0f, 0f, side == 0 ? 0.004f : Mathf.Abs(side) == 1 ? 0.008f + 0.016f * thin * own : -0.02f);
                    s.Add(p, (Vector3.forward + aside * (0.5f * side)).normalized, Stone);
                    far.Add(side == 0 ? i < Cracks ? t : (1f + 2f * t) / 3f : -1f);
                    if (k == 0 || c == 0) continue;
                    int here = s.Count - 1;
                    s.Triangle(here, here - 1, here - across);
                    s.Triangle(here - 1, here - across, here - across - 1);
                }
            }
        }
        s.Shade(0, (p, n, now) => Rock(p, n, now) * 0.75f);
        along = far.ToArray();
        return s;
    }

    static readonly Vector3[] down = { V(-0.5f, 0.98f, 0.02f), V(-0.92f, 1.04f, 0f), V(-1.32f, 0.86f, 0f), V(-1.54f, 0.45f, 0f), V(-1.58f, -0.08f, 0f) };

    // His gullet below the stone, out of the hole and down into the floor. What he swallows goes through it, see GluttonStone.
    static Sculpt Gullet()
    {
        var s = new Sculpt();
        s.Hide(Stone, GluttonStone.Rows, GluttonStone.Columns, (r, c) =>
        {
            Vector3 way = (Flesh.Bent(down, Mathf.Min(1f, r + 0.02f)) - Flesh.Bent(down, Mathf.Max(0f, r - 0.02f))).normalized;
            float side = 2f * c - 1f, high = Mathf.Cos(side * Mathf.PI / 2f);
            return On(Flesh.Bent(down, r) + V(-way.y, way.x, 0f) * (0.19f * side)) + V(0f, 0f, -0.05f + high * (0.13f + 0.014f * Mathf.Sin(r * 55f)));
        }, (p, n, r, c) => Rock(p, n, Stone.Color));
        if (s.Normals[GluttonStone.Rows / 2 * GluttonStone.Columns + GluttonStone.Columns / 2].z < 0f) throw new System.InvalidOperationException("The gullet looks into the wall.");
        return s;
    }

    // Stone and nothing but stone, without a joint: only what ran out of him makes it wet.
    public static Color Rock(Vector3 p, Vector3 n, Color now)
    {
        float rough = Flesh.Noise(p, 11f), large = Flesh.Noise(p, 1.3f), ring = Out(p) + Mathf.Max(0f, p.z - 0.6f);
        float under = Mathf.Abs(p.x) < 0.5f && p.y < 0.6f && p.z < 0.6f ? Flesh.Step(0.5f, 0.7f, Flesh.Noise(V(p.x, p.y * 0.1f, 0f), 15f)) : 0f;
        now = Color.Lerp(now, Color.Lerp(Flesh.Of("#6d6370"), Flesh.Of("#9a8f80"), large), 0.6f) * (0.8f + 0.4f * Flesh.Noise(p, 2.9f));
        now = Color.Lerp(now, Flesh.Of("#4d5c34"), 0.6f * Flesh.Step(0.55f, 0.78f, Flesh.Noise(p + V(5f, 0f, 0f), 2.6f)) * (0.4f + rough));
        now = Color.Lerp(now, Flesh.Of("#231c1e"), Mathf.Clamp01(0.7f * Flesh.Bell(ring - 1f, 0.13f) * (0.5f + rough)));
        now = Color.Lerp(now, Flesh.Of("#480a0c"), 0.75f * Flesh.Bell(ring - 0.93f, 0.1f) * Flesh.Step(0.4f, 0.65f, Flesh.Noise(p, 7f)));
        now = Color.Lerp(now, Flesh.Of("#3f4016"), 0.75f * under);
        return now * (0.82f + 0.32f * rough);
    }

    // ---- What grew

    // Like the roots of a tree: thick where they leave his skin, at its edge because that lies still, thin where they creep into the stones, with branches.
    static Sculpt Grown()
    {
        var s = new Sculpt();
        for (int i = 0; i < Roots; i++)
        {
            float angle = (i + 0.7f * Own(i, 31)) * 2f * Mathf.PI / Roots;
            Vector3 way = V(Mathf.Cos(angle), Mathf.Sin(angle), 0f), from = On(Rim(angle, 0.97f)) + V(0f, 0f, -0.03f);
            Creep(s, from, way, Mathf.Lerp(0.028f, 0.055f, Own(i, 35)), 15, i * 40, 2);
        }
        return s;
    }

    static void Creep(Sculpt s, Vector3 at, Vector3 way, float thick, int steps, int seed, int branches)
    {
        var path = new Vector3[steps];
        for (int k = 0; k < steps; k++)
        {
            float radius = thick * (1f - 0.85f * k / (steps - 1f));
            path[k] = On(at) + V(0f, 0f, Mathf.Lerp(-0.03f, 0.25f * radius, k / 1.5f));
            if (branches > 0 && radius > 0.011f && k > 2 && k % 4 == 3)
                Creep(s, path[k], Quaternion.Euler(0f, 0f, (Own(seed + k, 36) > 0.5f ? 1f : -1f) * Mathf.Lerp(28f, 65f, Own(seed + k, 37))) * way, radius * 0.62f, Mathf.Max(5, steps - k), seed + k * 7 + 3, branches - 1);
            way = Quaternion.Euler(0f, 0f, 62f * (Own(seed + k, 33) - 0.5f)) * way;
            at = path[k] + way * (0.03f + 0.035f * Own(seed + k, 32));
        }
        int first = s.Count;
        Vector3 begin = path[0];
        Vector3[] soft = Enumerable.Range(0, steps * 2).Select(i => Flesh.Bent(path, i / (steps * 2f - 1f))).ToArray();
        Rod(s, Root, soft, t => thick * (1f - 0.88f * t) * (1f + 0.2f * Mathf.Sin(t * 31f + seed) * Flesh.Noise(V(t * 9f, seed, 0f), 1f)), branches == 2 ? 10 : 7);
        // The colour of his skin where they begin, blue and dark further on.
        s.Shade(first, (p, n, now) => Color.Lerp(Color.Lerp(Flesh.Of("#8a5a62"), now, Flesh.Step(0.03f, 0.2f, (p - begin).magnitude)), Flesh.Of("#3c2148"), 0.7f * Flesh.Step(0.45f, 0.75f, Flesh.Noise(p, 9f))) * (0.75f + 0.45f * Flesh.Noise(p, 21f)));
    }

    // ---- What ran out

    // GluttonSlime gives these points their place.
    public static Sculpt Tubes(int count)
    {
        const int rows = GluttonSlime.Rows, around = GluttonSlime.Around;
        var s = new Sculpt();
        for (int tube = 0; tube < count; tube++)
        {
            int first = s.Count;
            for (int i = 0; i < rows * around; i++) s.Add(Vector3.zero, Vector3.up, Spit);
            for (int r = 0; r < rows - 1; r++) for (int k = 0; k < around; k++)
            {
                int a = first + r * around + k, b = first + r * around + (k + 1) % around;
                s.Exactly(a, b, a + around);
                s.Exactly(b, b + around, a + around);
            }
        }
        return s;
    }

    // Flat with a round edge, and bile and blood that do not mix.
    static Sculpt Puddle()
    {
        var s = new Sculpt();
        s.Hide(Bile, 24, 97, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, far = Edge(angle) * Mathf.Sin(r * Mathf.PI / 2f);
            return V(Mathf.Cos(angle) * far * 1.3f, 0.002f + (0.012f + 0.02f * Flesh.Noise(V(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r), 3.5f)) * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(r, 7f))), 0.52f + Mathf.Sin(angle) * far * 0.8f);
        }, (p, n, r, c) =>
        {
            Vector3 q = p + 0.12f * V(Flesh.Noise(p, 6f), 0f, Flesh.Noise(p + Vector3.one, 6f));
            Color now = Color.Lerp(Bile.Color, Blood.Color, 0.95f * Flesh.Step(0.5f, 0.62f, Flesh.Noise(q, 5.5f)));
            return Color.Lerp(now, Flesh.Of("#77763a"), 0.5f * Flesh.Step(0.7f, 0.8f, Flesh.Noise(p, 40f)));
        }, true);
        // It ferments.
        for (int i = 0; i < 16; i++)
        {
            float angle = i * 2.4f, far = 0.26f * Mathf.Sqrt(i / 16f) + 0.05f, size = Mathf.Lerp(0.008f, 0.035f, Own(i, 81) * Own(i, 82) * 2f);
            Vector3 at = V(Mathf.Cos(angle) * far * 1.3f, 0.016f, 0.52f + Mathf.Sin(angle) * far * 0.8f);
            s.Hide(Bile, 7, 13, (r, c) => at + size * V(Mathf.Sin(r * Mathf.PI / 2f) * Mathf.Cos(c * 2f * Mathf.PI), 0.7f * Mathf.Cos(r * Mathf.PI / 2f), Mathf.Sin(r * Mathf.PI / 2f) * Mathf.Sin(c * 2f * Mathf.PI)), (p, n, r, c) => Color.Lerp(Flesh.Of("#8a8c34"), Bile.Color, r), true);
        }
        return s;
    }

    static float Edge(float angle)
    {
        float Tongue(float at, float wide) => Flesh.Bell(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, at), wide);
        return 0.3f + 0.17f * Flesh.Noise(V(Mathf.Cos(angle) + 3f, 0f, Mathf.Sin(angle)), 1.6f) + 0.12f * Tongue(25f, 28f) + 0.16f * Tongue(200f, 22f);
    }
}
