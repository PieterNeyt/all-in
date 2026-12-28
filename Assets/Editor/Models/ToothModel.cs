using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LootModels;
using Real = ShopReal;

// The mouth that has grown over the door of the throne room, and the golden tooth that it misses. In real size and shut, as ToothShape says; ToothMouth moves its bones.
public static class ToothModel
{
    public const string Name = "Tooth mouth", Tooth = "Golden tooth";
    const int Bones = ToothShape.Count + ToothMouth.Skins + ToothMouth.Tongues + 1, Root = Bones - 1, Tongue = ToothShape.Count + ToothMouth.Skins;
    const float Flat = 0.058f, Large = 6f, TongueLong = 1f;

    static readonly Paint
        Skin = Paint.Of("#4a2a26", 0.5f).With(Pattern.Meat, "#1c0a0e", 1f), Lip = Paint.Of("#6e2420", 0.78f).With(Pattern.Meat, "#2c070b", 1f), Gum = Paint.Of("#7d2f2c", 0.92f).With(Pattern.Meat, "#34080d", 1f), Dark = Paint.Of("#1d0507", 0.8f).With(Pattern.Meat, "#060102", 1f),
        Bone = Paint.Of("#b3a27a", 0.8f).With(Pattern.Enamel, "#3a2410", 1f), Lick = Paint.Of("#7a3230", 0.93f).With(Pattern.Meat, "#3a0f14", 1f), Sinew = Paint.Of("#6a3a2e", 0.75f).With(Pattern.Meat, "#2a0a0c", 1f), Gold = Paint.Of("#b98527", 0.72f, 0.92f).With(Pattern.Metal, "#5c3a10", 9f);

    public static GameObject[] All()
    {
        GameObject tooth = Real.One(Tooth, Golden());
        return new[] { tooth, Mouth(tooth) };
    }

    // ---- The golden tooth: 36 cm, its bite to +z and its front up

    static Sculpt Golden()
    {
        var s = new Sculpt();
        s.Away(V(0f, 0.045f, 0.06f), Gold, 40, 49, (r, c) => Crown(r, c, 0.29f, 0.078f, 0.044f, 0.37f) + V(0f, 0.045f, -0.105f), (p, n, r, c) => Worn(p, r));
        foreach (float side in new[] { -1f, 1f })
            Rod(s, Gold, Real.Curve(10, V(side * 0.03f, 0.045f, -0.085f), V(side * 0.037f, 0.043f, -0.13f), V(side * 0.03f, 0.04f, -0.165f), V(side * 0.022f, 0.038f, -0.182f)), t => Mathf.Lerp(0.031f, 0.007f, t * t), 14);
        return s;
    }

    static Color Worn(Vector3 p, float r)
    {
        // Old blood where it sat before, and pale where it has bitten.
        float dirt = Flesh.Step(0.3f, 0.02f, r + 0.25f * (Patches(p, 30f) - 0.5f)), rubbed = Flesh.Step(0.72f, 0.98f, r) * Patches(p, 60f);
        return Color.Lerp(Color.Lerp(Gold.Color, Flesh.Of("#3a1408"), 0.75f * dirt), Flesh.Of("#e3b95a"), 0.55f * rubbed) * (0.75f + 0.4f * Patches(p, 18f));
    }

    // Along z from the gum: narrow, broad, and worn at an angle. Flat in front, hollow at the back.
    static Vector3 Crown(float r, float c, float length, float wide, float thick, float own)
    {
        r = 1f - Mathf.Pow(1f - r, 1.7f);
        float angle = c * 2f * Mathf.PI, x = Mathf.Cos(angle), y = Mathf.Sin(angle), end = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(r, 16f)));
        x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.55f);
        float body = Mathf.Lerp(0.76f, 1f, Mathf.SmoothStep(0f, 1f, r * 1.6f)), slope = 0.03f * (own - 0.5f) * x * Flesh.Step(0.6f, 1f, r), bulge = 0.12f * Mathf.Sin(r * 2.6f);
        // Three soft ridges down its front.
        float ridge = y > 0f ? 0.05f * Mathf.Cos(x * 6.5f + own) * (1f - r * 0.5f) : 0f;
        return V(x * wide * body * end, y * thick * (Mathf.Lerp(1.05f, 0.62f, r) + bulge + ridge) * end, length * r + slope);
    }

    // ---- The mouth

    static GameObject Mouth(GameObject tooth)
    {
        var root = new GameObject(Name);
        var meshes = new List<Mesh>();
        var mouth = root.AddComponent<ToothMouth>();
        mouth.Bones = new Transform[Bones];
        for (int i = 0; i < ToothShape.Count; i++)
        {
            Transform bone = mouth.Bones[i] = GiantModel.Joint($"Lip {i}", root.transform, Vector3.zero);
            ToothShape.Place(i, new ToothShape.Stance { Wave = -9f }, out Vector3 at, out Quaternion turn, out _);
            bone.SetLocalPositionAndRotation(at, turn);
        }
        for (int i = 0; i < ToothMouth.Skins; i++) mouth.Bones[ToothShape.Count + i] = GiantModel.Joint($"Skin {i}", root.transform, V((i == 0 ? -1f : 1f) * ToothShape.CornerX, ToothShape.Bite, -0.035f));
        for (int i = 0; i < ToothMouth.Tongues; i++) mouth.Bones[Tongue + i] = GiantModel.Joint($"Tongue {i}", root.transform, V(0f, 0f, TongueLong * i / (ToothMouth.Tongues - 1f)));
        mouth.Bones[Root] = GiantModel.Joint("Stone", root.transform, Vector3.zero);

        var cast = new GiantCast();
        Lips(cast);
        float[] lengths = Teeth(cast);
        Curtains(cast);
        TongueOf(cast);
        Holds(cast);
        mouth.Skin = GiantModel.Bending(meshes, root.transform, cast.ToMesh("Mouth", Array.ConvertAll(mouth.Bones, b => b.worldToLocalMatrix)), mouth.Bones);
        mouth.Skin.rootBone = mouth.Bones[Root];
        // Torn open and with its tongue out.
        mouth.Skin.localBounds = new Bounds(V(0f, 1.8f, 0.4f), V(4.2f, 3.9f, 1.8f));

        var gold = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(tooth, mouth.HoleBone);
        gold.transform.SetLocalPositionAndRotation(V(0f, LongAt(ToothShape.Hole) - 0.215f, 0.012f), Quaternion.LookRotation(Vector3.up, Vector3.forward));
        mouth.Gold = gold;

        (int a, int b, float thick, float snaps)[] pairs = Threads();
        Mesh slime = DemonGore.Slime(pairs.Length).ToMesh("Slime");
        meshes.Add(slime);
        Transform strings = GiantModel.Joint("Slime", root.transform, Vector3.zero);
        strings.localScale = Vector3.one * Large;
        strings.gameObject.AddComponent<MeshFilter>().sharedMesh = slime;
        strings.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        // It moves far away from where it was made.
        slime.bounds = new Bounds(V(0f, 1.8f, 0.4f) / Large, V(4.2f, 4.4f, 2f) / Large);
        mouth.Slime = new DemonSlime { Filter = strings.GetComponent<MeshFilter>(), Threads = pairs.Select((p, i) => new DemonSlime.Thread { Top = 2 * i, Bottom = 2 * i + 1, Thick = p.thick / Large, Snaps = p.snaps / Large }).ToArray() };
        mouth.Ends = pairs.SelectMany(p => new[] { p.a, p.b }).ToArray();
        mouth.Tips = pairs.SelectMany((p, i) => new[] { V(0.03f * Mathf.Sin(i * 2f), lengths[p.a] * 0.93f, 0.05f), V(0.03f * Mathf.Cos(i * 3f), lengths[p.b] * 0.93f, 0.05f) }).ToArray();

        // Nobody walks through the teeth beside the opening.
        mouth.Solid = new GameObject("Solid");
        mouth.Solid.transform.SetParent(root.transform, false);
        foreach (float side in new[] { -1f, 1f })
        {
            var box = mouth.Solid.AddComponent<BoxCollider>();
            (box.center, box.size) = (V(side * 1.54f, 1f, 0.13f), V(0.44f, 2f, 0.4f));
        }
        mouth.Solid.SetActive(false);
        GiantModel.Save(root, meshes, 40000);
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{Name}.prefab");
    }

    static float LongAt(int i) => Mathf.Abs(ToothShape.Along(i, out _).y - ToothShape.Bite);

    // Every row and column of a sheet belongs to a place on the ring.
    static void Bound(GiantCast cast, Sculpt s, Func<int, float> placeOf)
    {
        var place = new Dictionary<Vector3, float>();
        for (int i = 0; i < s.Points.Count; i++) place[s.Points[i]] = placeOf(i);
        cast.Add(s, int.MaxValue, null, p =>
        {
            float at = Mathf.Clamp(place[p], 0f, ToothShape.Count - 1f);
            int i = Mathf.Min((int)at, ToothShape.Count - 2);
            return GiantCast.Between(i, i + 1, at - i);
        });
    }

    // N is on to where the teeth point, z out of the door. Both ends are round.
    static Vector3 On(float place, float n, float z)
    {
        float end = Mathf.Min(place, ToothShape.Count - 1f - place), size = Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(1f - Mathf.Clamp01((end + 0.02f) / 0.45f), 2f)));
        Vector3 at = ToothShape.Along(place, out Vector3 inward);
        return at + inward * (0.03f + (n - 0.03f) * size) + Vector3.forward * (0.08f + (z - 0.08f) * size);
    }

    static Vector2 Through(Vector2[] line, float t)
    {
        float v = Mathf.Clamp01(t) * (line.Length - 1);
        int i = Mathf.Min(line.Length - 2, (int)v);
        float f = v - i;
        Vector2 a = line[Mathf.Max(0, i - 1)], b = line[i], c = line[i + 1], d = line[Mathf.Min(line.Length - 1, i + 2)];
        return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * (f * f) + (3f * b - a - 3f * c + d) * (f * f * f));
    }

    // 1 at the middle of a tooth and 0 between two of them.
    static float AtTooth(float place) => ToothShape.HasTooth(Mathf.RoundToInt(place)) ? Mathf.Cos(Mathf.PI * (place - Mathf.Round(place))) : 0.3f;

    static readonly Vector2[]
        skin = { P(-0.33f, -0.05f), P(-0.27f, 0.015f), P(-0.18f, 0.085f), P(-0.1f, 0.165f), P(-0.02f, 0.205f) },
        lip = { P(-0.02f, 0.205f), P(0.045f, 0.205f), P(0.088f, 0.17f), P(0.078f, 0.13f), P(0.04f, 0.108f) },
        gum = { P(0.04f, 0.108f), P(0.09f, 0.125f), P(0.15f, 0.118f), P(0.18f, 0.088f), P(0.16f, 0.03f), P(0.08f, -0.015f), P(-0.06f, -0.03f) };

    static void Lips(GiantCast cast)
    {
        const int Columns = 211;
        void Strip(Paint paint, Vector2[] line, int rows, Func<float, float, Vector2, Vector2> change, Func<Vector3, float, float, Color> tint)
        {
            var s = new Sculpt();
            // A little behind its own middle, so that all of it looks away from there.
            s.Away(ToothShape.Along(0.31f * (ToothShape.Count - 1), out Vector3 inward) + inward * 0.03f + Vector3.forward * 0.05f, paint, rows, Columns, (r, c) =>
            {
                float place = c * (ToothShape.Count - 1);
                Vector2 at = change(r, place, Through(line, r));
                return On(place, at.x, at.y);
            }, (p, n, r, c) => tint(p, r, c * (ToothShape.Count - 1)));
            Bound(cast, s, i => i % Columns / (Columns - 1f) * (ToothShape.Count - 1));
        }
        // Creases across the lips, as in every lip that has been dry for a long time.
        float Crease(float place) => Mathf.Pow(Flesh.Noise(V(place * 3.1f, 1f, 0f), 1f), 2f) - 0.6f * Mathf.Pow(Mathf.Abs(Mathf.Sin(place * 5.3f + 2f * Mathf.Sin(place * 1.7f))), 9f);
        float Lump(float place, float r) => Flesh.Noise(V(place * 0.55f, r * 2.2f, 3f), 1f) - 0.5f;

        Strip(Skin, skin, 12, (r, u, at) =>
        {
            float rim = 1f - r;
            return at + P(-0.07f * rim * Lump(u * 2.2f, 0.4f), 0.055f * Mathf.Sin(r * Mathf.PI) * Lump(u, r) + 0.014f * r * Crease(u));
        }, (p, r, u) => Color.Lerp(Color.Lerp(Flesh.Of("#120a09"), Flesh.Of("#4b2c27"), Flesh.Step(0f, 0.45f, r)), Flesh.Of("#6a2520"), Flesh.Step(0.55f, 1f, r)) * (0.65f + 0.7f * Flesh.Noise(p, 9f)));
        Strip(Lip, lip, 11, (r, u, at) => at + P(0.012f * Lump(u * 1.6f, 0f), 0f) + P(0.4f, 1f) * (0.014f * Crease(u) * Mathf.Cos(r * 1.5f)), (p, r, u) =>
        {
            // Split here and there, and raw inside the split.
            float split = Flesh.Step(0.5f, 0.75f, -Crease(u) * 1.6f);
            return Color.Lerp(Color.Lerp(Flesh.Of("#6f2a25"), Flesh.Of("#8a3330"), r), Flesh.Of("#2a0507"), 0.75f * split) * (0.7f + 0.5f * Flesh.Noise(p, 14f));
        });
        Strip(Gum, gum, 15, (r, u, at) =>
        {
            float tooth = AtTooth(u), front = Mathf.Sin(Mathf.Clamp01(r * 1.7f) * Mathf.PI), hole = Flesh.Bell(u - ToothShape.Hole, 0.42f);
            // Between two teeth it comes further down than before one; around the hole it is swollen.
            return at + P((0.035f - 0.055f * tooth) * Flesh.Step(0.15f, 0.45f, r) * Flesh.Step(0.95f, 0.6f, r) + 0.13f * hole * front, (0.012f - 0.02f * tooth * (1f - hole)) * front + 0.02f * hole * front - 0.06f * hole * Flesh.Bell(r - 0.5f, 0.12f));
        }, (p, r, u) =>
        {
            float hole = Flesh.Bell(u - ToothShape.Hole, 0.45f), edge = Flesh.Bell(r - 0.42f, 0.12f);
            Color all = Color.Lerp(Color.Lerp(Flesh.Of("#8a3a35"), Flesh.Of("#4a1418"), edge * 0.8f), Flesh.Of("#170406"), Flesh.Step(0.5f, 0.8f, r));
            return Color.Lerp(all, Flesh.Of("#560608"), 0.8f * hole) * (0.7f + 0.55f * Flesh.Noise(p, 17f));
        });
    }

    // Gives how long every one is.
    static float[] Teeth(GiantCast cast)
    {
        var random = new System.Random(29);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var lengths = new float[ToothShape.Count];
        for (int i = 0; i < ToothShape.Count; i++)
        {
            if (!ToothShape.HasTooth(i)) continue;
            bool isUpper = ToothShape.IsUpper(i);
            Vector3 at = ToothShape.Along(i, out Vector3 inward);
            // Up or down, not to the middle of the ring: they have to meet.
            Vector3 way = Vector3.Slerp(inward, isUpper ? Vector3.down : Vector3.up, 0.85f).normalized, side = Vector3.Cross(way, Vector3.forward);
            float own = R(0f, 1f), length = lengths[i] = Mathf.Abs(at.y - ToothShape.Bite) + R(-0.035f, 0.02f), wide = (isUpper ? 0.17f : 0.195f) * R(0.47f, 0.52f), lean = R(-0.05f, 0.05f), yaw = R(-9f, 9f), ahead = R(-0.012f, 0.014f);
            if (i == ToothShape.Hole)
            {
                Socket(cast, at, way, side);
                continue;
            }
            // One is broken off, one is dead and one has been knocked aside.
            bool isBroken = i == ToothShape.FirstUpper + 3, isDead = i == ToothShape.FirstUpper + 9 || i == 3;
            if (isBroken) (lengths[i], length) = (length * 0.62f, length * 0.62f);
            Quaternion turn = Quaternion.LookRotation((way + side * lean).normalized, Quaternion.AngleAxis(yaw, way) * Vector3.forward);
            Vector3 from = at + way * 0.03f + Vector3.forward * (Flat + ahead);
            Color enamel = isDead ? Flesh.Of("#4a3a28") : Color.Lerp(Flesh.Of("#c2b48c"), Flesh.Of("#9a7c44"), own);
            var tooth = new Sculpt();
            tooth.Away(from + way * length * 0.5f, Bone, 15, 21, (r, c) =>
            {
                Vector3 p = Crown(r, c, length - 0.03f, wide, isUpper ? 0.056f : 0.05f, own);
                if (isBroken) p.z -= 0.09f * Flesh.Step(0.75f, 1f, r) * (0.5f + 0.5f * Mathf.Sin(p.x * 60f + 2f));
                return from + turn * p;
            }, (p, n, r, c) =>
            {
                float root = Flesh.Step(0.42f, 0.12f, r + 0.22f * (Flesh.Noise(p, 26f) - 0.5f)), blood = Flesh.Step(0.55f, 0.8f, Flesh.Noise(V(p.x * 3f, p.y * 0.6f, 2f), 9f)) * Flesh.Step(0.85f, 0.1f, r);
                return Color.Lerp(Color.Lerp(enamel, Flesh.Of("#2f1a0c"), 0.85f * root), Flesh.Of("#3d0506"), 0.7f * blood) * (0.75f + 0.35f * own);
            });
            int bone = i;
            Vector3 bite = at + way * length;
            cast.Add(tooth, int.MaxValue, p => 0.2f + 0.35f * Flesh.Step(0.4f, 0.12f, (p - at).magnitude) + 0.35f * Flesh.Step(0.07f, 0.01f, Mathf.Abs(Vector3.Dot(p - bite, way))), _ => GiantCast.Between(bone, bone, 0f));
        }
        return lengths;
    }

    // A pit with a raw edge, and what is left of the old one.
    static void Socket(GiantCast cast, Vector3 at, Vector3 way, Vector3 side)
    {
        var s = new Sculpt();
        s.Away(at + way * 0.1f + Vector3.forward * Flat, Dark, 8, 17, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, wide = Mathf.Lerp(0.074f, 0.015f, r * r) * (1f + 0.1f * Mathf.Sin(angle * 5f));
            return at + way * (0.25f - 0.1f * r) + side * (Mathf.Cos(angle) * wide) + Vector3.forward * (Flat + 0.012f + Mathf.Sin(angle) * wide * 0.6f);
        }, (p, n, r, c) => Color.Lerp(Flesh.Of("#8a1a18"), Flesh.Of("#120203"), Flesh.Step(0f, 0.4f, r)));
        cast.Add(s, int.MaxValue, null, _ => GiantCast.Between(ToothShape.Hole, ToothShape.Hole, 0f));
        for (int i = 0; i < 4; i++)
        {
            float own = i * 1.7f;
            var shred = new Sculpt();
            Vector3 from = at + way * 0.24f + side * (0.06f * Mathf.Cos(own)) + Vector3.forward * (Flat + 0.03f * Mathf.Sin(own) + 0.02f);
            shred.Cord(Gum, 7, 6, t => from + Vector3.down * ((0.05f + 0.03f * Mathf.Sin(own * 3f)) * t) + side * (0.01f * Mathf.Sin(t * 5f + own)), (r, c) => 0.011f * (1f - 0.85f * r), Vector3.forward, (p, n, r, c) => Color.Lerp(Flesh.Of("#7a1c1a"), Flesh.Of("#3a0608"), r));
            cast.Add(shred, int.MaxValue, null, _ => GiantCast.Between(ToothShape.Hole, ToothShape.Hole, 0f));
        }
    }

    // The skin behind the teeth, in two halves that are torn from the middle on.
    static void Curtains(GiantCast cast)
    {
        for (int half = 0; half < ToothMouth.Skins; half++)
        {
            float side = half == 0 ? -1f : 1f;
            int bone = ToothShape.Count + half;
            var s = new Sculpt();
            s.Away(V(side * 0.6f, ToothShape.Bite, -5f), Dark, 13, 25, (r, c) =>
            {
                float x = side * (ToothShape.CornerX * c - (1f - c) * (0.05f + 0.035f * Mathf.Sin(r * 31f) + 0.02f * Mathf.Sin(r * 74f))), high = 0.6f * Mathf.Pow(Mathf.Max(0.02f, 1f - Mathf.Pow(Mathf.Abs(x) / 1.42f, 2.8f)), 0.55f);
                return V(x, ToothShape.Bite + (r * 2f - 1f) * high, -0.035f + 0.012f * Mathf.Sin(x * 17f + r * 5f) * (1f - c));
            }, (p, n, r, c) => Color.Lerp(Flesh.Of("#22070a"), Flesh.Of("#070102"), Flesh.Bell(r - 0.5f, 0.3f)) * (0.6f + 0.8f * Flesh.Noise(p, 12f)));
            cast.Add(s, int.MaxValue, null, _ => GiantCast.Between(bone, bone, 0f));
        }
    }

    // Flat and heavy, with a groove, buds and a tip that is thin enough to feel with.
    static void TongueOf(GiantCast cast)
    {
        var s = new Sculpt();
        s.Cord(Lick, 46, 26, t => V(0f, 0f, TongueLong * t), (r, c) =>
        {
            float x = Mathf.Cos(c * 2f * Mathf.PI), y = Mathf.Sin(c * 2f * Mathf.PI), slim = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(r, 7f))) * Mathf.Lerp(1f, 0.5f, r * r);
            float buds = 0.05f * (Flesh.Noise(V(x * 3f, y * 2f, r * 26f), 1f) - 0.5f);
            return 0.155f * slim * (0.3f + 0.7f * Mathf.Abs(x) * Mathf.Abs(x) - 0.09f * Flesh.Bell(x, 0.2f) + buds) + 1e-5f;
        }, V(0f, 1f, 0f), (p, n, r, c) => Color.Lerp(Color.Lerp(Flesh.Of("#4a161a"), Flesh.Of("#8a4440"), r), Flesh.Of("#a08878"), 0.3f * Flesh.Step(0.5f, 0.75f, Flesh.Noise(p, 22f)) * Mathf.Clamp01(n.y)) * (0.7f + 0.5f * Flesh.Noise(p, 31f)));
        cast.Add(s, int.MaxValue, null, p =>
        {
            float at = Mathf.Clamp(p.z / TongueLong, 0f, 0.9999f) * (ToothMouth.Tongues - 1);
            return GiantCast.Between(Tongue + (int)at, Tongue + (int)at + 1, at - (int)at);
        });
    }

    // With these it holds on to the stone, on both sides.
    static void Holds(GiantCast cast)
    {
        const int Each = 11;
        for (int k = 0; k < 2 * Each; k++)
        {
            float side = k < Each ? -1f : 1f, own = Mathf.Repeat(k * 0.618f, 1f), t0 = (k % Each + 0.5f) / Each;
            int bone = Mathf.RoundToInt(Mathf.Lerp(ToothShape.Lowers - 1, ToothShape.FirstUpper + 2, t0));
            if (side > 0f) bone = ToothShape.Count - 1 - bone;
            Vector3 lip = ToothShape.Along(bone, out Vector3 inward) - inward * 0.13f + Vector3.forward * 0.13f, stone = V(side * Mathf.Lerp(1.52f, 1.76f, own), Mathf.Lerp(0.62f, 2.05f, t0) + 0.12f * (own - 0.5f), -0.05f);
            var s = new Sculpt();
            const int Rows = 13, Around = 8;
            float thick = Mathf.Lerp(0.014f, 0.04f, own * own);
            s.Cord(Sinew, Rows, Around, t => Vector3.Lerp(lip, stone, t) + Vector3.forward * (0.05f * Mathf.Sin(t * Mathf.PI)) + Vector3.up * (0.03f * Mathf.Sin(t * 5f + own * 9f)), (r, c) => thick * (0.55f + 2.6f * Mathf.Pow(Mathf.Abs(r - 0.45f), 2f) + 2.4f * Flesh.Step(0.82f, 1f, r)), Vector3.forward, (p, n, r, c) => Color.Lerp(Flesh.Of("#74352c"), Flesh.Of("#1a0c0b"), Flesh.Step(0.3f, 1f, r)) * (0.65f + 0.6f * Flesh.Noise(p, 19f)));
            var share = new Dictionary<Vector3, float>();
            for (int i = 0; i < s.Points.Count; i++) share[s.Points[i]] = i / (Around + 1) / (Rows - 1f);
            cast.Add(s, int.MaxValue, null, p => GiantCast.Between(bone, Root, share[p]));
        }
    }

    // From an upper to the lower tooth below it, or the one beside that; two over the place where it tears.
    static (int a, int b, float thick, float snaps)[] Threads()
    {
        int middle = ToothShape.Count / 2, last = ToothShape.Count - 1;
        int Below(int upper, int beside)
        {
            float x = ToothShape.Along(upper, out _).x;
            return Enumerable.Range(1, last - 1).Where(i => ToothShape.HasTooth(i) && !ToothShape.IsUpper(i)).OrderBy(i => Mathf.Abs(ToothShape.Along(i, out _).x - x)).ElementAt(beside);
        }
        var all = new List<(int, int, float, float)>();
        foreach (int off in new[] { -6, -5, -4, -2, -2, -1, 0, 0, 2, 3, 3, 4, 5, 6 })
        {
            float own = Mathf.Repeat(all.Count * 0.618f + 0.2f, 1f);
            all.Add((middle + off, Below(middle + off, all.Count % 2), Mathf.Lerp(0.007f, 0.02f, own * own), Mathf.Lerp(0.35f, 1.5f, Mathf.Repeat(all.Count * 0.382f + 0.1f, 1f))));
        }
        all.Add((1, last - 1, 0.018f, 1.3f));
        all.Add((2, last - 2, 0.011f, 1.7f));
        return all.ToArray();
    }
}
