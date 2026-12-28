using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static HellShape;

// Everything of hell that is a mesh, in one file: here the sea, the cliff with the damned, the edge and the islands. Rock, roots, busts and skulls are free models (FreeModels), the rest is ours.
public static partial class WoodsHellModels
{
    const string Path = "Assets/Models/Woods hell.asset", First = "Woods hell";
    public const string Sea = First, Cliff = "Hell cliff", CliffRocks = "Hell cliff rocks", Damned = "Hell damned", Machines = "Hell machines", RimRock = "Hell rim", Heads = "Hell stone heads", Ghost = "Hell ghost", Card = "Hell mark", Solid = "Hell slab solid", Row = "Hell procession", Roots = "Hell roots", Bones = "Hell bones";
    public static string Island(int kind) => "Hell island " + kind;
    public static string IslandPeople(int kind) => "Hell island people " + kind;
    public static string Slab(int kind) => "Hell slab " + kind;
    public const int Islands = 3, Slabs = 3;
    // Where they stand between the trees, and which way.
    public static readonly (Vector3 at, float turn, float size)[] DemonsAt =
    {
        (V(-4.6f, 0f, 78.5f), 70f, 1f), (V(6.9f, 0f, 87.5f), 235f, 1.12f), (V(1.6f, 0f, 99.5f), 110f, 1.05f), (V(9.2f, 0f, 105.5f), 260f, 1.2f), (V(-0.6f, 0f, 112.5f), 95f, 1f), (V(-15.5f, 0f, 98.5f), 140f, 1.3f),
    };

    static readonly Paint Stone = Paint.Of("#c9b8ae", 0.3f), Skin = Paint.Of("#c08468", 0.3f), Ash = Paint.Of("#7d6a62", 0.2f), Char = Paint.Of("#33211d", 0.3f), Raw = Paint.Of("#a83a2a", 0.6f), Bone = Paint.Of("#c8b48c", 0.4f), Iron = Paint.Of("#2b2320", 0.4f), Hot = Paint.Of("#ff6a18", 0f, 0f, 3f), White = Paint.Of("#ffd27a", 0f, 0f, 5f), Tooth = Paint.Of("#b7a06c", 0.6f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float N(Vector3 p, float often) => Flesh.Noise(p, often) - 0.5f;

    static System.Random random;
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    static readonly List<string> report = new List<string>();

    public static string All()
    {
        report.Clear();
        AssetDatabase.DeleteAsset(Path);
        random = new System.Random(666);
        MakeSea();
        MakeCliff();
        MakeDamned();
        MakeRim();
        MakeHeads();
        for (int i = 0; i < Islands; i++) MakeIsland(i);
        for (int i = 0; i < Slabs; i++) MakeSlab(i);
        MakeGate();
        MakeGiant();
        MakeDemon();
        MakeGhost();
        MakeSmall();
        MakeMan();
        AssetDatabase.SaveAssets();
        return string.Join("\n", report);
    }

    public static Mesh Get(string name) => AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Mesh>().First(m => m.name == name);

    static void Keep(Mesh mesh)
    {
        if (mesh.name == First) AssetDatabase.CreateAsset(mesh, Path);
        else AssetDatabase.AddObjectToAsset(mesh, Path);
        report.Add($"{mesh.name}: {mesh.GetIndexCount(0) / 3:N0}{(mesh.lodCount > 1 ? $", far away {mesh.GetIndexCount(0, mesh.lodCount - 1) / 3:N0}" : "")}");
    }

    static void Keep(string name, Sculpt s)
    {
        Mesh mesh = s.ToMesh(name);
        mesh.SetUVs(3, new Vector4[mesh.vertexCount]);
        Slim.Levels(mesh);
        Keep(mesh);
    }

    // ---- The sea, and the stone heads that sink in it

    static void MakeSea()
    {
        var s = new Sculpt();
        s.Sheet(Stone, (r, c) => (V(Mathf.Lerp(180f, -430f, r), WoodsMap.Sea, Mathf.Lerp(-260f, 380f, c)), Vector3.up), 34, 46);
        Keep(s.ToMesh(Sea));
    }

    static void MakeHeads()
    {
        var s = new Sculpt();
        // A bust is half a metre: these are as high as a house, and one looks at you out of the lava.
        foreach ((Vector3 at, Vector3 turn, float size) in new[] { (V(-62f, -15.5f, 71f), V(8f, 78f, 16f), 44f), (V(-88f, -20f, 34f), V(-24f, 112f, -9f), 62f), (V(-50f, -14f, 12f), V(30f, 40f, 60f), 36f), (V(-116f, -23f, 88f), V(4f, 96f, 27f), 74f) })
            FreeModels.Put(s, "Marble bust", Stone.Times(0.8f), at, Quaternion.Euler(turn), Vector3.one * size);
        foreach ((Vector3 at, Vector3 turn, float size) in new[] { (V(-46f, -11.5f, 52f), V(-14f, 80f, 20f), 3.6f), (V(-27.5f, -11.2f, 64f), V(10f, 40f, -30f), 2.2f), (V(-42f, -11.8f, 22f), V(0f, 60f, 10f), 4.2f), (V(-52f, -11.6f, 90f), V(20f, 100f, -24f), 3.2f) })
            FreeModels.Put(s, "Skull", Bone.Times(0.8f), at, Quaternion.Euler(turn), Vector3.one * size);
        Keep(Heads, s);
    }

    // ---- The cliff with the damned

    static readonly Vector3[] foot = { V(-24f, 0f, 196f), V(-37f, 0f, 168f), V(-45f, 0f, 142f), V(-48f, 0f, 118f), V(-60f, 0f, 98f), V(-84f, 0f, 90f) };
    static readonly float[] ledges = { -6f, 2.5f, 10f, 18.5f, 27.5f, 37f };
    const float LedgeDeep = 3.4f, Highest = 52f;

    static float Top(float u) => 40f + 13f * N(V(u * 9f, 0f, 2f), 1.3f) + 5f * N(V(u * 40f, 0f, 5f), 1f);

    // On its face: how far along, how high. Every ledge is a step back.
    static Vector3 OnCliff(float u, float y, out Vector3 outward)
    {
        Vector3 at = Flesh.Bent(foot, u), along = (Flesh.Bent(foot, Mathf.Min(1f, u + 0.01f)) - Flesh.Bent(foot, Mathf.Max(0f, u - 0.01f))).normalized;
        outward = V(-along.z, 0f, along.x);
        if (outward.x < 0f) outward = -outward;
        float back = 0.16f * y;
        foreach (float ledge in ledges) back += LedgeDeep * Flesh.Step(ledge - 0.25f, ledge + 0.25f, y);
        Vector3 p = V(at.x, y, at.z);
        back += 5.5f * N(V(p.z * 0.09f, y * 0.035f, 1f), 1f) + 2f * N(p * 0.3f, 1f) + 0.7f * N(p, 1f);
        // No ledge is level, and none runs on.
        return at - outward * back + Vector3.up * (y + 5f * N(V(u * 8f, y * 0.05f, 3f), 1f) * Flesh.Step(-12f, -3f, y));
    }

    // Lava that comes down over it, and what glows on the ledges: everybody who hangs there stands black before it.
    static float Burning(float u, float y)
    {
        float falls = Flesh.Step(0.05f, 0.015f, Mathf.Abs(N(V(u * 13f, y * 0.012f, 8f), 1f))), low = 0f;
        foreach (float ledge in ledges) if (y > ledge) low = 1f - Mathf.Clamp01((y - ledge - 0.3f) / 4.5f);
        return Mathf.Max(falls, 0.8f * low * low * Flesh.Step(0.4f, 0.62f, Flesh.Noise(V(u * 26f, y * 0.1f, 4f), 1f)));
    }

    static void Weave(Sculpt s, int first, int rows, int columns)
    {
        for (int r = 0; r < rows - 1; r++) for (int c = 0; c < columns - 1; c++)
            {
                int a = first + r * columns + c, b = a + columns;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
    }

    static void MakeCliff()
    {
        var s = new Sculpt();
        var rows = new List<float> { WoodsMap.Sea - 2f };
        for (int i = 0; i < ledges.Length; i++)
        {
            float next = i + 1 < ledges.Length ? ledges[i + 1] : Highest;
            rows.AddRange(new[] { ledges[i] - 0.3f, ledges[i] - 0.05f, ledges[i] + 0.05f, ledges[i] + 0.3f });
            for (int k = 1; k < 4; k++) rows.Add(Mathf.Lerp(ledges[i] + 0.3f, next - 0.3f, k / 4f));
        }
        rows.Add(Highest);
        const int Along = 150;
        foreach (float row in rows)
            for (int c = 0; c < Along; c++)
            {
                float u = c / (Along - 1f), y = Mathf.Min(row, Top(u));
                Vector3 p = OnCliff(u, y, out Vector3 outward), a = OnCliff(u + 0.004f, y, out _) - p, b = OnCliff(u, y + 0.35f, out _) - p, normal = Vector3.Cross(a, b).normalized;
                if (Vector3.Dot(normal, outward + Vector3.up) < 0f) normal = -normal;
                float hot = Burning(u, y);
                s.Add(p, normal, hot > 0.02f ? Paint.Of("#ff5a14", 0.2f, 0f, 1.7f * hot) : Stone.Times(0.5f + 0.5f * Flesh.Noise(p, 0.3f)));
            }
        Weave(s, 0, rows.Count, Along);
        Keep(Cliff, s);

        // Real rock before it, so that its edge is not ours.
        var rocks = new Sculpt();
        foreach ((float u, float y, float size) in new[] { (0.16f, -12f, 2.1f), (0.33f, 17f, 1.1f), (0.44f, -12f, 2.4f), (0.55f, 27f, 1.2f), (0.7f, -12f, 2.2f), (0.83f, 9f, 1.1f), (0.95f, -12f, 3f), (0.62f, 38f, 1.3f) })
        {
            Vector3 at = OnCliff(u, y, out Vector3 outward);
            FreeModels.Put(rocks, "Rock face", Stone.Times(0.85f), at - outward * 2f, Quaternion.LookRotation(-outward) * Quaternion.Euler(R(-8f, 8f), R(-20f, 20f), R(-12f, 12f)), new Vector3(1.3f, 1f, 1f) * size);
        }
        for (int i = 0; i < 9; i++)
        {
            float u = i / 8f;
            Vector3 at = OnCliff(u, Top(u) - 7f, out Vector3 outward);
            FreeModels.Put(rocks, i % 3 == 0 ? "Dead trunk" : "Rock face", Stone.Times(0.5f), at, Quaternion.LookRotation(-outward) * Quaternion.Euler(R(-20f, 10f), R(-30f, 30f), i % 3 == 0 ? 80f : R(-30f, 30f)), Vector3.one * (i % 3 == 0 ? R(3f, 4.6f) : R(1.3f, 2.2f)));
        }
        Keep(CliffRocks, rocks);
    }

    static void MakeDamned()
    {
        HellShape people = new HellShape(), iron = new HellShape();
        Paint[] skins = { Skin.Times(1.5f), Ash.Times(1.6f), Skin, Raw.Times(1.4f), Ash };
        const float Large = 2.5f;
        for (int level = 0; level < ledges.Length - 1; level++)
        {
            float y = ledges[level] + 0.3f;
            for (float u = 0.05f + 0.01f * level; u < 0.97f; u += R(0.02f, 0.034f))
            {
                Vector3 at = OnCliff(u, y, out Vector3 outward) + outward * 1.7f;
                if (y > Top(u) - 6f) continue;
                at.y -= 0.25f;
                Paint skin = skins[random.Next(skins.Length)].Times(R(0.75f, 1.2f));
                Torture(people, iron, random.Next(level == 0 ? 6 : 9), at, outward, skin, R(0f, 0.68f), Large * R(0.95f, 1.15f));
            }
        }
        // At the foot they climb out of the lava, over each other.
        for (int k = 0; k < 34; k++)
        {
            Vector3 at = OnCliff(R(0.08f, 0.96f), -9.5f, out Vector3 outward) + outward * R(0f, 3f);
            people.Person(Begs, skins[random.Next(skins.Length)], at + Vector3.up * R(-2.4f, 1.6f), Quaternion.LookRotation(-outward) * Quaternion.Euler(R(10f, 40f), R(-40f, 40f), 0f), 1.9f);
            people.Moves(Way.Writhes, at, R(0f, 0.98f));
        }
        Keep(people.ToMesh(Damned));
        Keep(iron.ToMesh(Machines));

        // Those who still have to go: bent, one behind the other.
        var row = new HellShape();
        for (int k = 0; k < 16; k++)
        {
            Vector3 at = V(0f, 0f, -1.6f * k);
            row.Person(Stoops, skins[k * 3 % skins.Length].Times(R(0.7f, 1.1f)), at, Quaternion.identity, R(1.02f, 1.12f), 6);
            row.Moves(Way.Walks, at, k * 0.37f);
        }
        Keep(row.ToMesh(Row));
    }

    static void Torture(HellShape people, HellShape iron, int what, Vector3 at, Vector3 outward, Paint skin, float own, float size)
    {
        Quaternion turn = Quaternion.LookRotation(outward);
        void Beam(float high, float ahead)
        {
            iron.Thin(Iron, new[] { at + turn * V(0f, 0f, -1.6f), at + turn * V(0f, high, -1.4f), at + turn * V(0f, high + 0.1f, ahead) }, _ => 0.13f, 4);
            iron.Moves(Way.Still, at, 0f);
        }
        switch (what)
        {
            // Out of the rock, with everything he has.
            case 0:
            case 1:
                people.Person(Begs, skin, at + Vector3.down * size * R(0.2f, 0.9f), turn * Quaternion.Euler(0f, R(-50f, 50f), 0f), size);
                people.Moves(Way.Writhes, at, own);
                break;
            // Beaten, and the one who beats.
            case 2:
                people.Person(Kneels, skin, at, turn * Quaternion.Euler(0f, R(-40f, 40f), 0f), size);
                people.Moves(Way.Writhes, at, own);
                Tormentor(people, iron, at + turn * V(2.6f, 0f, -0.3f), turn * Quaternion.Euler(0f, -80f, 0f), own);
                break;
            // On a beam, one by the hands and one by the feet.
            case 3:
            case 4:
                float high = R(4.6f, 6.2f);
                Beam(high, 1.7f);
                for (int k = 0; k < 2; k++)
                {
                    Vector3 top = at + turn * V(0f, high, 0.3f + 1.3f * k), end = top + Vector3.down * R(0.6f, 1.6f);
                    iron.Thin(Iron, new[] { top, end }, _ => 0.035f, 3);
                    iron.Moves(Way.Swings, top, own + 0.3f * k);
                    people.Person(k == 0 ? ByHands : ByFeet, skin, end, turn * Quaternion.Euler(0f, R(0f, 360f), 0f), size);
                    people.Moves(Way.Swings, top, own + 0.3f * k);
                }
                break;
            // On the wheel, that never stops.
            case 5:
                Vector3 hub = at + turn * V(0f, 2.7f, 0.2f);
                Vector3 Rim(float a) => V(0f, Mathf.Sin(a), Mathf.Cos(a)) * 2f;
                iron.Thin(Iron, new[] { at + turn * V(0f, 0f, -0.9f), hub }, _ => 0.13f, 4);
                iron.Moves(Way.Still, at, 0f);
                iron.Thin(Iron, Enumerable.Range(0, 15).Select(i => hub + V(0.1f, 0f, 0f) + Rim(i * Mathf.PI / 7f)).ToArray(), _ => 0.09f, 4);
                for (int k = 0; k < 3; k++) iron.Thin(Iron, new[] { hub + Rim(k * 1.047f), hub - Rim(k * 1.047f) }, _ => 0.05f, 3);
                iron.Moves(Way.Wheels, hub, own);
                people.Person(Spread, skin, hub + Vector3.right * 0.22f, Quaternion.Euler(0f, 90f, 0f), size);
                people.Moves(Way.Wheels, hub, own);
                break;
            // On a stake.
            case 6:
                float stake = R(2.4f, 3.6f);
                iron.Thin(Iron, new[] { at, at + Vector3.up * (stake + 1.1f) }, t => Mathf.Lerp(0.12f, 0.02f, t), 4);
                iron.Moves(Way.Still, at, 0f);
                people.Person(OnStake, skin, at + Vector3.up * stake, turn * Quaternion.Euler(0f, R(-90f, 90f), 0f), size);
                people.Moves(Way.Writhes, at + Vector3.up * stake, own);
                break;
            // Over the edge.
            case 7:
                people.Person(Spread, skin, at + outward * 2.4f, turn, size);
                people.Moves(Way.Falls, at + outward * 2.4f, own);
                break;
            // Pulled up on a rope and let go.
            default:
                Beam(7.2f, 1.3f);
                people.Person(ByHands, skin, at + turn * V(0f, 6.7f, 0.9f), turn, size);
                people.Moves(Way.Hoisted, at + turn * V(0f, 7.2f, 0.9f), own);
                break;
        }
    }

    // Three times as tall, thin, with horns, and an arm that never gets tired.
    static void Tormentor(HellShape people, HellShape iron, Vector3 at, Quaternion turn, float own)
    {
        const float Tall = 2.7f;
        Body one = Begs;
        (one.Hand[0], one.Elbow[0]) = (V(-0.4f, 0.8f, 0.3f), V(-0.4f, 1.05f, 0f));
        // The arm that strikes is a piece of its own.
        (one.Elbow[1], one.Hand[1]) = (one.Chest + V(0.2f, 0.05f, 0f), one.Chest + V(0.2f, 0.06f, 0f));
        people.Person(one, Char, at, turn, Tall);
        foreach (float side in new[] { -1f, 1f }) people.Thin(Char, new[] { V(side * 0.07f, 1.72f, 0f), V(side * 0.24f, 1.86f, -0.04f), V(side * 0.22f, 2.1f, 0.06f) }.Select(p => at + turn * (p * Tall)).ToArray(), t => 0.13f * (1f - 0.9f * t), 4);
        people.Moves(Way.Still, at, 0f);
        Vector3 shoulder = at + turn * (V(0.2f, 1.4f, 0f) * Tall), elbow = shoulder + Vector3.up + turn * V(0.3f, 0f, -0.3f), hand = elbow + Vector3.up * 0.9f;
        people.Thin(Char, new[] { shoulder, elbow, hand }, t => 0.17f - 0.07f * t, 5);
        people.Moves(Way.Strikes, shoulder, own);
        iron.Thin(Iron, new[] { hand, hand + turn * V(0f, 1.2f, -0.6f), hand + turn * V(0f, 1.5f, -2.3f) }, t => 0.05f, 3);
        iron.Moves(Way.Strikes, shoulder, own);
    }

    // ---- Where the ground is torn off

    static void MakeRim()
    {
        var s = new Sculpt();
        const int Rows = 9, Along = 90;
        Vector3 At(float down, float z) => V(WoodsLandGround.Edge(z) + 0.5f - 0.9f * down - 1.6f * N(V(z * 0.4f, down * 3f, 0f), 1f) * Mathf.Min(1f, down * 6f) - 1.1f * down * down, Mathf.Lerp(-0.25f, WoodsMap.Sea - 1.5f, down), z);
        for (int r = 0; r < Rows; r++) for (int c = 0; c < Along; c++)
            {
                float v = r / (Rows - 1f), z = Mathf.Lerp(66.5f, 143f, c / (Along - 1f));
                Vector3 p = At(v, z), normal = Vector3.Cross(At(v, z + 0.2f) - p, At(v + 0.02f, z) - p).normalized;
                if (normal.x > 0f) normal = -normal;
                s.Add(p, normal, Stone.Times(0.6f + 0.6f * Flesh.Noise(p, 0.8f)));
            }
        Weave(s, 0, Rows, Along);
        // Rock that sticks out along the edge, never where somebody walks.
        for (float z = 70f; z < 140f; z += R(3.2f, 6f))
            if (Mathf.Abs(z - WoodsMap.Gate.z) > 6.5f) FreeModels.Put(s, "Rock face", Stone.Times(0.75f), V(WoodsLandGround.Edge(z) - 0.1f, -2.9f, z), Quaternion.Euler(R(-10f, 10f), 90f + R(-30f, 30f), R(-14f, 14f)), Vector3.one * R(0.7f, 0.95f));
        Keep(RimRock, s);
    }

    // ---- Islands, and those one walks on

    static void Lump(Sculpt s, float wide, float deep, float seed, int rings, int around)
    {
        int first = s.Count, row = around + 1;
        for (int r = 0; r <= rings; r++) for (int c = 0; c <= around; c++)
            {
                float a = 2f * Mathf.PI * (c % around) / around, v = r / (float)rings;
                // The top is flat up to its edge, below it runs together in points.
                float far = v < 0.25f ? v / 0.25f : Mathf.Pow(1f - (v - 0.25f) / 0.75f, 0.75f);
                Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), own = Vector3.up * seed;
                float edge = wide * (1.02f + 0.16f * N(way * 1.4f + own, 1.3f) + 0.12f * N(way * 3f + own, 1.9f));
                float down = v < 0.25f ? 0.012f * wide * N(way * (4f * far) + own, 1.5f) * far : -deep * Mathf.Pow((v - 0.25f) / 0.75f, 1.15f) * (0.75f + 0.8f * Flesh.Noise(way * 2.2f + own, 1.7f));
                Vector3 p = way * (edge * far) + Vector3.up * down;
                // Broken rock below, in shelves.
                if (v > 0.28f) p += way * (wide * (0.34f * N(p / wide * 2.6f + own, 1f) + 0.2f * N(p / wide * 6f + own, 1f))) + Vector3.up * (deep * 0.16f * N(V(p.x, 0f, p.z) / wide * 4f + own, 1f));
                float hot = Flesh.Step(0.4f, 0.9f, v) * Flesh.Step(0.42f, 0.6f, Flesh.Noise(p + own, 3.2f / wide));
                s.Add(p, Vector3.up, hot > 0.4f ? Paint.Of("#ff5a14", 0.1f, 0f, 1.6f * hot) : Stone.Times(0.7f + 0.5f * Flesh.Noise(p, 1.1f)));
            }
        Weave(s, first, rings + 1, row);
        var normals = new Vector3[s.Count - first];
        for (int r = 0; r < rings; r++) for (int c = 0; c < around; c++)
            {
                int a = r * row + c;
                Vector3 p = s.Points[first + a], facing = Vector3.Cross(s.Points[first + a + 1] - p, s.Points[first + a + row] - p) + Vector3.Cross(s.Points[first + a + row + 1] - s.Points[first + a + 1], s.Points[first + a + row] - s.Points[first + a + 1]);
                if (Vector3.Dot(facing, r * 4 < rings ? Vector3.up : p - Vector3.down * deep * 0.3f) < 0f) facing = -facing;
                foreach (int k in new[] { a, r * row + (c + 1) % around, a + row, (r + 1) * row + (c + 1) % around }) normals[k] += facing;
            }
        int at = 0;
        s.Reshape(first, s.Count, (p, _) => { int k = at++; return (p, normals[k - k % row + k % row % around].normalized); });
    }

    // Lava that has run over its edge and hangs there.
    static void Drips(Sculpt s, float wide, float deep, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float a = R(0f, 6.28f), far = R(0.15f, 0.7f) * wide, length = R(0.35f, 1.1f) * deep;
            // Out of its underside, never through its top.
            float under = 1f - Mathf.Pow(far / wide, 1.33f);
            Vector3 from = V(Mathf.Cos(a) * far, -deep * Mathf.Lerp(0.28f, 0.75f, under), Mathf.Sin(a) * far);
            s.Tube(Hot.Times(R(0.6f, 1f)), new[] { from + Vector3.up * 0.06f * deep, from + Vector3.down * length * 0.5f, from + Vector3.down * length * 0.93f, from + Vector3.down * length }, t => wide * (t < 0.6f ? Mathf.Lerp(0.03f, 0.003f, t / 0.6f) : t < 0.95f ? 0.008f : 0.002f), 5);
        }
    }

    static void MakeIsland(int kind)
    {
        var s = new Sculpt();
        const float Wide = 6f;
        float deep = new[] { 7f, 5f, 9f }[kind];
        Lump(s, Wide, deep, kind * 7.3f, 14, 26);
        FreeModels.Put(s, "Rock face", Stone.Times(0.8f), V(1.5f, -4.4f, -1f), Quaternion.Euler(170f, kind * 90f, 8f), Vector3.one * 1.7f);
        Drips(s, Wide, deep, 12);
        Keep(Island(kind), s);

        var people = new HellShape();
        // Pieces of somebody who was as large as the giant.
        if (kind == 0)
        {
            people.Limb(Skin.Times(0.8f), V(-1.5f, -0.6f, 0f), V(-2.2f, 4.2f, 0.4f), V(0.2f, 7.6f, 0.8f), 0.95f, 0.45f);
            people.Moves(Way.Writhes, V(-1.5f, -6f, 0f), 0.3f);
            people.Limb(Raw, V(2.6f, 0.1f, 2f), V(5.6f, 0.3f, 1f), V(7f, -3f, 0.8f), 0.7f, 0.2f);
        }
        else if (kind == 1)
        {
            FreeModels.Put(people.S, "Marble bust", Skin.Times(0.7f), V(0f, -0.9f, 0f), Quaternion.Euler(-28f, 60f, 14f), Vector3.one * 17f);
            people.Limb(Skin.Times(0.7f), V(-3f, -0.2f, -2f), V(-5.8f, 0.8f, -2.4f), V(-6.6f, -3.2f, -2.2f), 0.75f, 0.1f);
        }
        else
        {
            for (int i = 0; i < 4; i++) people.Limb(i % 2 == 0 ? Raw : Skin.Times(0.7f), V(-3f + 2f * i, -0.4f, R(-2f, 2f)), V(-3.4f + 2.2f * i, 2.4f, R(-2f, 2f)), V(-3.6f + 2.5f * i, R(3.4f, 5f), R(-2.5f, 2.5f)), 0.5f, R(0.2f, 0.7f));
            people.Moves(Way.Writhes, V(0f, -4f, 0f), 0.6f);
            FreeModels.Put(people.S, "Skull", Bone, V(2.5f, 1.3f, 2.5f), Quaternion.Euler(-10f, 30f, 12f), Vector3.one * 1.1f);
        }
        people.Moves(Way.Still, Vector3.zero, 0f);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f + R(0f, 0.3f), far = R(0.75f, 0.98f) * Wide;
            Vector3 top = V(Mathf.Cos(a) * far, -0.4f, Mathf.Sin(a) * far), end = top + Vector3.down * R(1.5f, 6f);
            people.Thin(Iron, new[] { top, end }, _ => 0.04f, 3);
            people.Person(i % 3 == 0 ? ByHands : ByFeet, i % 2 == 0 ? Skin : Ash, end, Quaternion.Euler(0f, R(0f, 360f), 0f), 1.15f);
            people.Moves(Way.Swings, top, R(0f, 0.98f));
        }
        for (int i = 0; i < 6; i++)
        {
            Vector3 at = V(R(-3.4f, 3.4f), -0.3f, R(-3.4f, 3.4f));
            people.Person(i % 2 == 0 ? Begs : Curled, Ash.Times(R(0.7f, 1.2f)), at, Quaternion.Euler(0f, R(0f, 360f), 0f), 1.1f);
            people.Moves(Way.Writhes, at, R(0f, 0.98f));
        }
        Keep(people.ToMesh(IslandPeople(kind)));
    }

    // As large as one metre; the setup makes them as wide as WoodsChase says.
    static void MakeSlab(int kind)
    {
        var s = new Sculpt();
        Lump(s, 1f, 1.05f, 40f + kind * 3.1f, 14, 30);
        Drips(s, 1f, 1.2f, 7);
        Keep(Slab(kind), s);
    }

    // ---- Small things

    static void Ball(Sculpt s, Paint paint, Vector3 at, float size, int rows = 9)
    {
        s.Sheet(paint, (r, c) =>
        {
            float a = r * Mathf.PI, b = c * 2f * Mathf.PI;
            Vector3 p = V(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
            return (at + p * size, p);
        }, rows, 2 * rows - 3);
    }

    static void MakeGhost()
    {
        var one = new Volume().Ball(V(0f, 1.72f, 0f), V(0.11f, 0.15f, 0.12f), 0.05f).Limb(V(0f, 1.5f, 0f), V(0f, 1.62f, 0f), 0.06f, 0.05f, 0.05f).Ball(V(0f, 1.32f, 0f), V(0.21f, 0.24f, 0.13f), 0.08f).Limb(V(0f, 1.2f, 0f), V(0f, 0.2f, -0.12f), 0.17f, 0.05f, 0.1f)
            .Limb(V(-0.2f, 1.46f, 0f), V(-0.3f, 1.2f, 0.26f), 0.05f, 0.038f, 0.05f).Limb(V(-0.3f, 1.2f, 0.26f), V(-0.2f, 1.34f, 0.62f), 0.038f, 0.02f, 0.03f)
            .Limb(V(0.2f, 1.46f, 0f), V(0.34f, 1.14f, 0.22f), 0.05f, 0.038f, 0.05f).Limb(V(0.34f, 1.14f, 0.22f), V(0.24f, 1.22f, 0.6f), 0.038f, 0.02f, 0.03f)
            .CarveBall(V(0f, 1.62f, 0.14f), V(0.045f, 0.075f, 0.08f), 0.02f);
        var s = new Sculpt();
        one.Skin(s, Ash, 0.045f);
        Sculpt.Lighten(1f, s);
        foreach (float side in new[] { -1f, 1f }) Ball(s, Paint.Of("#ffb060", 0f, 0f, 1.5f), V(side * 0.042f, 1.755f, 0.105f), 0.014f, 5);
        Keep(Ghost, s);
    }

    static void MakeSmall()
    {
        var card = new Sculpt();
        card.Sheet(Stone, (r, c) => (V(2f * c - 1f, 0f, 2f * r - 1f), Vector3.up), 2, 2);
        Keep(card.ToMesh(Card));
        // To stand on: flat, round, one metre.
        var solid = new Sculpt();
        solid.Lathe(Stone, Vector3.zero, Vector3.up, 14, new Vector2(0.001f, 0f), new Vector2(0.98f, 0f), new Vector2(0.9f, -0.5f), new Vector2(0.001f, -0.5f));
        Keep(solid.ToMesh(Solid));
        // Roots that come up beside the way, and what is left of who was here before.
        var roots = new Sculpt();
        FreeModels.Put(roots, "Root cluster", Paint.Of("#7c6455", 0.4f), Vector3.zero, Quaternion.identity, Vector3.one * 1.3f);
        Keep(Roots, roots);
        var bones = new Sculpt();
        for (int i = 0; i < 5; i++) FreeModels.Put(bones, "Skull", Bone.Times(R(0.5f, 0.9f)), V(R(-0.3f, 0.3f), 0.1f + 0.05f * i, R(-0.3f, 0.3f)), Quaternion.Euler(R(-40f, 40f), R(0f, 360f), R(-40f, 40f)), Vector3.one * 0.1f);
        Keep(Bones, bones);
    }
}
