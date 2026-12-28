using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Stonework;

// The room in which the doll castle stands. Human metres, floor at 0; the finale shows it sixty times as large, so what lies on the table needs the detail of furniture.
public static partial class NurseryModel
{
    public const string Name = "Nursery";
    public const float Scale = 60f, TableHigh = 0.74f;
    const float HalfX = 2.5f, HalfZ = 2.2f, High = 2.6f, Panel = 0.86f;

    static readonly Paint Paper = Paint.Of("#5d6157", 0.05f).With(Pattern.Paper, "#40443c", 0.5f), Stripe = Paint.Of("#515549", 0.05f), Rabbit = Paint.Of("#8e8a78", 0.05f), RabbitDark = Paint.Of("#26241f", 0.1f), Teeth = Paint.Of("#c9c1a4", 0.2f), Damp = Paint.Of("#2f3029", 0.05f),
        Paintwork = Paint.Of("#77705f", 0.14f).With(Pattern.Wood, "#5a5447", 0.5f), Floorboard = Paint.Of("#4a3525", 0.14f).With(Pattern.Wood, "#22170f", 0.6f), Gap = Paint.Of("#0b0806", 0.05f), Plaster = Paint.Of("#6e6a60", 0.05f).With(Pattern.Plaster, "#4d4940", 0.5f),
        TableWood = Paint.Of("#5e4029", 0.22f).With(Pattern.Wood, "#2b1a10", 0.35f), Dark = Paint.Of("#2c1c13", 0.2f).With(Pattern.Wood, "#120b07", 0.5f), Shelfwood = Paint.Of("#3f2a1c", 0.2f, 0f, 0.05f).With(Pattern.Wood, "#1a100a", 0.12f), Brass = Paint.Of("#a37a35", 0.55f, 0.75f), Steel = Paint.Of("#8b8d90", 0.6f, 0.85f),
        Iron = Paint.Of("#2a2927", 0.35f, 0.6f), China = Paint.Of("#c2bdb0", 0.6f), Cotton = Paint.Of("#a99f8a", 0.03f), Linen = Paint.Of("#8f8268", 0.04f).With(Pattern.Cloth, "#6d6049", 0.12f), Sheet = Paint.Of("#8c8778", 0.03f).With(Pattern.Cloth, "#6c675a", 0.25f), Red = Paint.Of("#6a2420", 0.12f), Void = Paint.Of("#030303", 0f);

    [MenuItem("Hotel/Models/Nursery")]
    public static string Build()
    {
        var root = new GameObject(Name);
        Transform lid = DollMesh.Joint("Lid", root.transform), shelf = DollMesh.Joint("Shelf", root.transform), empty = DollMesh.Joint("Empty place", root.transform, V(2.35f, 1.337f, 0f));
        Seed(613);
        PutWithoutShadow("Room", root.transform, Room);
        Put("Table", root.transform, Table);
        Put("Sewing", root.transform, Sewing);
        Put("Drawing", root.transform, Drawing);
        DollMesh.Show("Half dolls", root.transform, HalfDolls());
        Put("Rag doll", root.transform, RagDoll);
        Put("Teacup", root.transform, Teacup);
        Put("Horse", root.transform, Horse);
        Put("Cot", root.transform, Cot);
        Put("Wardrobe", root.transform, Wardrobe);
        Put("Toys", root.transform, Toys);
        PutWithoutShadow("Window", root.transform, Window);
        PutWithoutShadow("Moon", root.transform, Moon);
        PutWithoutShadow("Ceiling", lid, Ceiling);
        PutWithoutShadow("Lamp", lid, Lamp);
        PutWithoutShadow("Planks", shelf, Planks);
        Dolls(shelf.gameObject.AddComponent<DollShelf>());
        Write(shelf, "Name of the shelf", V(2.324f, 1.5325f, 0f), Written.Hand.Round, "MY FRIENDS", 0.0016f, 0.3f);
        Put("Clean feet", empty, CleanFeet);
        Put("Plate", empty, s => Plate(s, V(-0.0262f, -0.0085f, 0f), 0.0125f, 0.0045f));
        Write(empty, "Name", V(-0.0272f, -0.0085f, 0f), Written.Hand.Neat, "YOU", 0.00042f, 0.024f);

        foreach (string name in new[] { "Room", "Ceiling", "Horse", "Cot", "Wardrobe", "Toys", "Planks" })
        {
            MeshFilter part = root.GetComponentsInChildren<MeshFilter>().First(f => f.name == name);
            part.sharedMesh = DollMesh.Made(Shone(DollMesh.Fine(part.sharedMesh, 0.8f)));
        }

        GameObject saved = DollMesh.Save(root);
        var parts = saved.GetComponentsInChildren<MeshFilter>(true);
        return string.Join(", ", parts.Select(f => $"{f.name} {f.sharedMesh.GetIndexCount(0) / 3:N0}")) + $"\n{parts.Length} renderers, {parts.Sum(f => (long)f.sharedMesh.GetIndexCount(0) / 3):N0} triangles, {saved.GetComponentInChildren<DollShelf>().Dolls.Length} dolls";
    }

    static void Put(string name, Transform parent, Action<Sculpt> make)
    {
        var s = new Sculpt();
        make(s);
        DollMesh.Show(name, parent, DollMesh.Made(name, s));
    }

    // The sun of the finale stands outside of it.
    static void PutWithoutShadow(string name, Transform parent, Action<Sculpt> make)
    {
        Put(name, parent, make);
        parent.Find(name).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // The lamp is warm, the window cold, and the finale has no lights to spare for the walls: so theirs is painted on.
    static Mesh Shone(Mesh mesh)
    {
        Vector3[] points = mesh.vertices, normals = mesh.normals;
        Color[] colors = mesh.colors;
        List<Vector4> surfaces = DollMesh.Channel(mesh, 0), seconds = DollMesh.Channel(mesh, 2);
        for (int i = 0; i < points.Length; i++)
        {
            if (surfaces[i].z > 0.5f) continue;
            float From(Vector3 at, float reach)
            {
                Vector3 to = at - points[i];
                return (0.35f + 0.65f * Mathf.Clamp01(Vector3.Dot(normals[i], to.normalized))) / (0.4f + to.sqrMagnitude / reach);
            }
            Vector3 light = V(1f, 0.7f, 0.42f) * (0.9f * From(V(0f, 1.95f, 0.35f), 5f)) + V(0.4f, 0.6f, 1f) * (0.8f * From(V(-HalfX, 1.6f, 0f), 2f)) + V(0.1f, 0.12f, 0.16f);
            float much = Mathf.Max(light.x, light.y, light.z);
            Vector3 tint = Vector3.Lerp(Vector3.one, light / much, 0.6f);
            colors[i] = new Color(colors[i].r * tint.x, colors[i].g * tint.y, colors[i].b * tint.z, colors[i].a);
            seconds[i] = Vector4.Scale(seconds[i], new Vector4(tint.x, tint.y, tint.z, 1f));
            surfaces[i] = new Vector4(surfaces[i].x, surfaces[i].y, much, surfaces[i].w);
        }
        mesh.SetColors(colors);
        mesh.SetUVs(0, surfaces);
        mesh.SetUVs(2, seconds);
        return mesh;
    }

    static void Write(Transform parent, string name, Vector3 at, Written.Hand hand, string words, float size, float wide)
    {
        Transform joint = DollMesh.Joint(name, parent, at, 90f);
        var written = joint.gameObject.AddComponent<Written>();
        (written.What, written.By, written.Words, written.Size, written.Wide, written.Clay) = (global::Drawing.Words, hand, words, size, wide, Model.Clay());
    }

    static void Block(Sculpt s, Paint paint, float x0, float x1, float y0, float y1, float z0, float z1) =>
        s.Prism(paint, V((x0 + x1) / 2f, y0, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f), V((x0 + x1) / 2f, y1, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f));

    // ---- The room

    static WallFace[] Walls() => new[]
    {
        new WallFace(V(0f, 0f, HalfZ), Vector3.right, Vector3.back), new WallFace(V(0f, 0f, -HalfZ), Vector3.left, Vector3.forward),
        new WallFace(V(HalfX, 0f, 0f), Vector3.back, Vector3.left), new WallFace(V(-HalfX, 0f, 0f), Vector3.forward, Vector3.right),
    };

    static void Room(Sculpt s)
    {
        for (int row = 0; row < 32; row++)
        {
            float z0 = -HalfZ + row * 2f * HalfZ / 32f, z1 = z0 + 2f * HalfZ / 32f, x = -HalfX;
            while (x < HalfX)
            {
                float end = Mathf.Min(HalfX, x + R(0.9f, 2f));
                if (HalfX - end < 0.4f) end = HalfX;
                float high = R(-0.003f, 0.002f);
                Flat(s, Floorboard.Times(R(0.7f, 1.15f)), Vector3.up, V(x + 0.002f, high, z0 + 0.003f), V(end - 0.002f, high, z0 + 0.003f), V(end - 0.002f, high, z1 - 0.003f), V(x + 0.002f, high, z1 - 0.003f));
                x = end;
            }
        }
        Flat(s, Gap, Vector3.up, V(-HalfX, -0.008f, -HalfZ), V(HalfX, -0.008f, -HalfZ), V(HalfX, -0.008f, HalfZ), V(-HalfX, -0.008f, HalfZ));
        // A round rug under the table, in rings like a target.
        for (int i = 0; i < 6; i++) s.Lathe((i % 2 == 0 ? Red : Linen).Times(0.6f), V(0f, 0.002f + 0.0015f * i, 0f), Vector3.up, 40, H(1.75f - 0.3f * i, 0f), H(1.74f - 0.3f * i, 0.008f), H(i == 5 ? 0f : 1.44f - 0.3f * i, 0.008f));

        int number = 0;
        foreach (WallFace f in Walls())
        {
            float half = Mathf.Abs(f.Out.x) > 0.5f ? HalfZ : HalfX;
            Flat(s, Paper, f, -half, half, Panel, High);
            for (float u = -half + 0.06f; u < half - 0.1f; u += 0.24f) Flat(s, Stripe, f, u, u + 0.1f, Panel, High, 0.0015f);
            // Below it boards, a rail and a skirting.
            int boards = Mathf.RoundToInt(2f * half / 0.16f);
            for (int i = 0; i < boards; i++)
            {
                float u = -half + 2f * half * (i + 0.5f) / boards;
                Block(s, f, Paintwork.Times(R(0.8f, 1.1f)), u - half / boards + 0.003f, u + half / boards - 0.003f, 0f, Panel, 0.012f);
            }
            Block(s, f, Paintwork.Times(1.1f), -half, half, Panel, Panel + 0.045f, 0.035f);
            Block(s, f, Paintwork.Times(0.9f), -half, half, 0f, 0.13f, 0.03f);
            // Rabbits on all of it. They all look at the table.
            for (int row = 0; row < 7; row++)
                for (float u = -half + 0.18f + (row % 2) * 0.12f; u < half - 0.1f; u += 0.24f) Bunny(s, f, u, Panel + 0.15f + row * 0.235f, number++);
            for (int i = 0; i < 3; i++) Filth.Stain(s, Damp, f, R(-half * 0.8f, half * 0.8f), R(2.2f, 2.5f), 0.004f, R(0.1f, 0.25f), R(0.1f, 0.4f));
        }
        // The door behind him, a little open, and the light of a corridor.
        WallFace back = Walls()[1];
        Flat(s, Void, back, -2.05f, -1.15f, 0f, 2.05f, 0.036f);
        Flat(s, Paint.Of("#ffb35c", 0f, 0f, 1.3f), back, -1.24f, -1.18f, 0.01f, 2.02f, 0.038f);
        Block(s, back, Dark, -2.12f, -2.03f, 0f, 2.12f, 0.06f);
        Block(s, back, Dark, -1.17f, -1.08f, 0f, 2.12f, 0.06f);
        Block(s, back, Dark, -2.12f, -1.08f, 2.05f, 2.14f, 0.07f);
        var leaf = new WallFace(back.At(-2.03f, 0f, 0.06f), Quaternion.Euler(0f, 9f, 0f) * back.Right, Quaternion.Euler(0f, 9f, 0f) * back.Out);
        Block(s, leaf, Paintwork.Times(0.8f), 0f, 0.84f, 0.01f, 2.03f, 0.03f);
        foreach (float v in new[] { 0.18f, 1.12f }) foreach (float u in new[] { 0.09f, 0.47f }) Block(s, leaf, Paintwork.Times(0.65f), u, u + 0.28f, v, v + 0.78f, 0.038f);
        s.Lathe(Brass, leaf.At(0.78f, 1f, 0.03f), leaf.Out, 10, H(0.012f, 0f), H(0.012f, 0.03f), H(0.03f, 0.045f), H(0.03f, 0.06f), H(0f, 0.07f));
        s.Shade(0, (p, n, c) =>
        {
            float corner = Mathf.Min(HalfX - Mathf.Abs(p.x), HalfZ - Mathf.Abs(p.z)), dark = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(Mathf.Max(corner / 0.6f, 0f) + (n.y > 0.5f ? 0f : 0.55f)));
            return c * (dark * Mathf.Lerp(0.72f, 1.12f, Field(p, 0.5f, 7)));
        });
    }

    static void Block(Sculpt s, WallFace f, Paint paint, float u0, float u1, float v0, float v1, float deep)
    {
        Vector3 a = f.At(u0, v0, deep), b = f.At(u1, v0, deep), c = f.At(u1, v1, deep), d = f.At(u0, v1, deep);
        Flat(s, paint, f.Out, a, b, c, d);
        Flat(s, paint, f.Up, d, c, c - f.Out * deep, d - f.Out * deep);
        Flat(s, paint, -f.Up, a, b, b - f.Out * deep, a - f.Out * deep);
        Flat(s, paint, f.Right, b, c, c - f.Out * deep, b - f.Out * deep);
        Flat(s, paint, -f.Right, a, d, d - f.Out * deep, a - f.Out * deep);
    }

    // Upright like a person, with a row of teeth. One in nine has turned its head right round, one in thirteen has none.
    static void Bunny(Sculpt s, WallFace f, float u, float v, int number)
    {
        const float d = 0.003f;
        // Which way the table is along this wall.
        float side = Vector3.Dot(-f.At(u, 0f), f.Right) > 0f ? 1f : -1f;
        if (number % 9 == 4) side = -side;
        Vector3 P(float x, float y, float more = 0f) => f.At(u + x * side, v + y, d + more);
        Paint fur = Rabbit.Times(R(0.75f, 1.05f));
        Flat(s, fur, f.Out, P(-0.022f, -0.06f), P(0.02f, -0.06f), P(0.026f, -0.03f), P(0.014f, 0.012f), P(-0.014f, 0.012f), P(-0.03f, -0.03f));
        Flat(s, fur, f.Out, P(0.014f, -0.012f), P(0.034f, -0.028f), P(0.034f, -0.036f), P(0.01f, -0.024f));
        if (number % 13 == 6) { Flat(s, Red.Times(0.6f), f.Out, P(-0.014f, 0.012f, 0.0005f), P(0.014f, 0.012f, 0.0005f), P(0.004f, 0.002f, 0.0005f), P(0f, -0.03f, 0.0005f), P(-0.003f, 0.001f, 0.0005f)); return; }
        Flat(s, fur, f.Out, P(-0.018f, 0.018f), P(0.004f, 0.008f), P(0.028f, 0.016f), P(0.024f, 0.034f), P(0.002f, 0.044f), P(-0.018f, 0.034f));
        Flat(s, fur, f.Out, P(-0.014f, 0.036f), P(-0.004f, 0.04f), P(-0.012f, 0.084f), P(-0.022f, 0.078f));
        Flat(s, fur, f.Out, P(-0.003f, 0.04f), P(0.006f, 0.04f), P(0.004f, 0.086f), P(-0.005f, 0.086f));
        Flat(s, RabbitDark, f.Out, P(0.005f, 0.03f, 0.0005f), P(0.011f, 0.03f, 0.0005f), P(0.011f, 0.037f, 0.0005f), P(0.005f, 0.037f, 0.0005f));
        Flat(s, Teeth, f.Out, P(0f, 0.016f, 0.0005f), P(0.024f, 0.02f, 0.0005f), P(0.023f, 0.0245f, 0.0005f), P(0f, 0.0205f, 0.0005f));
    }

    static void Ceiling(Sculpt s)
    {
        Flat(s, Plaster, Vector3.down, V(-HalfX, High, -HalfZ), V(HalfX, High, -HalfZ), V(HalfX, High, HalfZ), V(-HalfX, High, HalfZ));
        Flat(s, Dark, Vector3.up, V(-HalfX, High + 0.02f, -HalfZ), V(HalfX, High + 0.02f, -HalfZ), V(HalfX, High + 0.02f, HalfZ), V(-HalfX, High + 0.02f, HalfZ));
        for (int i = 0; i < 5; i++) Block(s, Dark, -HalfX, HalfX, High - 0.09f, High, -1.8f + i * 0.9f - 0.045f, -1.8f + i * 0.9f + 0.045f);
        foreach (float x in Sides) Block(s, Paintwork, Mathf.Min(x * HalfX, x * (HalfX - 0.06f)), Mathf.Max(x * HalfX, x * (HalfX - 0.06f)), High - 0.08f, High, -HalfZ, HalfZ);
        foreach (float z in Sides) Block(s, Paintwork, -HalfX, HalfX, High - 0.08f, High, Mathf.Min(z * HalfZ, z * (HalfZ - 0.06f)), Mathf.Max(z * HalfZ, z * (HalfZ - 0.06f)));
        var down = new WallFace(V(0f, High - 0.002f, 0f), Vector3.right, Vector3.forward, Vector3.down);
        for (int i = 0; i < 6; i++) Filth.Stain(s, Damp, down, R(-2f, 2f), -1.35f + 0.9f * (i % 4), 0f, R(0.15f, 0.4f), R(0.12f, 0.3f));
        foreach (float x in Sides) foreach (float z in Sides) Filth.Cobweb(s, V(x * 2.38f, High - 0.12f, z * 2.08f), V(x * 2.46f, High - 0.55f, z * 2.17f), V(x * 1.8f, High - 0.09f, z * 2.17f), V(x * 2.1f, High - 0.1f, z * 1.7f), V(x * 2.47f, High - 0.1f, z * 1.5f), V(x * 2.47f, High - 0.42f, z * 1.9f));
        s.Shade(0, (p, n, c) => c * Mathf.Lerp(0.6f, 1.1f, Field(p, 0.6f, 9)));
    }

    // Enamel, with a bulb. It hangs from the ceiling and so it goes with it.
    static void Lamp(Sculpt s)
    {
        Vector3 at = V(0f, 1.98f, 0.35f);
        s.Tube(Iron, 0.006f, 6, V(0f, High, 0.35f), V(0.004f, 2.35f, 0.352f), at + Vector3.up * 0.15f);
        s.Lathe(Paint.Of("#3b4a44", 0.5f), at, Vector3.up, 28, H(0.24f, 0f), H(0.21f, 0.035f), H(0.1f, 0.1f), H(0.04f, 0.13f), H(0.035f, 0.18f), H(0f, 0.19f));
        s.Lathe(Paint.Of("#d8b27a", 0.3f, 0f, 0.55f), at, Vector3.up, 28, H(0f, 0.122f), H(0.036f, 0.12f), H(0.095f, 0.092f), H(0.205f, 0.03f), H(0.238f, 0f));
        s.Lathe(Paint.Of("#ffcf8a", 0.4f, 0f, 3f), at + Vector3.up * 0.01f, Vector3.up, 14, H(0f, 0f), H(0.022f, 0.006f), H(0.034f, 0.028f), H(0.028f, 0.055f), H(0.014f, 0.08f), H(0.014f, 0.11f));
        Filth.Cobweb(s, at + V(0.12f, 0.13f, 0f), at + V(0.05f, 0.3f, 0f), at + V(0.23f, 0.02f, 0.02f), at + V(0.18f, 0.05f, 0.09f), at + V(0.01f, 0.45f, 0.02f));
    }

    // ---- What stands against the walls

    static void Horse(Sculpt s)
    {
        int from = s.Count;
        Paint coat = Paint.Of("#8a8374", 0.22f);
        var body = new Volume();
        body.Limb(V(0f, 0.62f, -0.2f), V(0f, 0.6f, 0.2f), 0.13f, 0.125f).Limb(V(0f, 0.66f, 0.2f), V(0f, 0.92f, 0.36f), 0.1f, 0.065f, 0.05f).Limb(V(0f, 0.95f, 0.36f), V(0f, 0.84f, 0.56f), 0.068f, 0.042f, 0.03f);
        foreach (float x in Sides)
        {
            body.Limb(V(x * 0.085f, 0.56f, 0.2f), V(x * 0.13f, 0.16f, 0.42f), 0.055f, 0.028f, 0.03f).Limb(V(x * 0.085f, 0.58f, -0.22f), V(x * 0.13f, 0.16f, -0.42f), 0.065f, 0.028f, 0.03f);
            body.Limb(V(x * 0.04f, 1f, 0.33f), V(x * 0.05f, 1.08f, 0.32f), 0.02f, 0.006f, 0.01f);
        }
        // The mouth is open, and too wide.
        body.CarveBall(V(0f, 0.805f, 0.58f), V(0.05f, 0.016f, 0.09f));
        body.Skin(s, coat, 0.034f);
        foreach (float x in Sides)
        {
            var rocker = Enumerable.Range(0, 13).Select(i => V(x * 0.14f, 0.05f + 0.13f * Mathf.Pow((i - 6f) / 6f, 2f), -0.66f + i * 0.11f)).ToArray();
            s.Tube(Red, 0.024f, 7, rocker);
            s.Lathe(Teeth, V(x * 0.047f, 0.955f, 0.42f), V(x, 0.1f, 0.25f), 10, H(0.022f, 0f), H(0.018f, 0.012f), H(0f, 0.016f));
            s.Lathe(Paint.Of("#080606", 0.7f), V(x * 0.056f, 0.957f, 0.424f), V(x, 0.1f, 0.25f), 8, H(0.01f, 0f), H(0.009f, 0.007f), H(0f, 0.009f));
            for (int i = 0; i < 6; i++) Block(s, Teeth, x > 0f ? 0.004f : -0.032f, x > 0f ? 0.032f : -0.004f, 0.81f, 0.826f, 0.5f + i * 0.014f, 0.511f + i * 0.014f);
        }
        foreach (float z in new[] { -0.36f, 0.36f }) Block(s, Dark, -0.15f, 0.15f, 0.12f, 0.145f, z - 0.03f, z + 0.03f);
        s.Box(Red, V(0f, 0.745f, -0.02f), V(0.1f, 0.03f, 0.14f), 0.025f);
        for (int i = 0; i < 12; i++) s.Tube(Dark, new[] { V(0f, 0.72f + i * 0.027f, 0.13f + i * 0.0185f), V(R(-0.05f, 0.05f), 0.7f + i * 0.026f, 0.08f + i * 0.018f), V(R(-0.09f, 0.09f), 0.6f + i * 0.026f, 0.08f + i * 0.018f) }, t => 0.012f * (1f - 0.8f * t), 5);
        s.Tube(Dark, new[] { V(0f, 0.68f, -0.32f), V(0f, 0.68f, -0.42f), V(0.02f, 0.5f, -0.47f), V(0.03f, 0.36f, -0.44f) }, t => 0.02f * (1f - 0.7f * t), 6);
        s.Shade(from, (p, n, c) => c * Mathf.Lerp(0.45f, 1.05f, Mathf.SmoothStep(0f, 1f, Field(p * 6f, 0.7f, 3) * 1.4f)));
        s.Move(from, V(-1.45f, 0f, 1.15f), Quaternion.Euler(0f, 128f, 0f), 1f);
    }

    // Some bars have been pushed apart, from the inside.
    static void Cot(Sculpt s)
    {
        int from = s.Count;
        const float x = 0.62f, z = 0.34f;
        foreach (float a in Sides)
        {
            foreach (float b in Sides) s.Lathe(Iron, V(a * x, 0f, b * z), Vector3.up, 8, H(0.022f, 0f), H(0.018f, 0.05f), H(0.018f, 1.12f), H(0.034f, 1.15f), H(0.034f, 1.18f), H(0f, 1.21f));
            foreach (float y in new[] { 0.36f, 1.02f }) s.Tube(Iron, 0.013f, 6, V(-x, y, a * z), V(x, y, a * z));
            foreach (float y in new[] { 0.36f, 1.1f }) s.Tube(Iron, 0.013f, 6, V(a * x, y, -z), V(a * x, y, z));
            for (int i = 1; i < 14; i++)
            {
                float at = -x + 2f * x * i / 14f, push = a < 0f && (i == 6 || i == 7) ? (i == 6 ? -0.05f : 0.055f) : 0f;
                s.Tube(Iron, 0.0075f, 5, V(at, 0.36f, a * z), V(at + push, 0.68f, a * z + Mathf.Abs(push) * a * 0.6f), V(at, 1.02f, a * z));
            }
            for (int i = 1; i < 8; i++) s.Tube(Iron, 0.0075f, 5, V(a * x, 0.36f, -z + 2f * z * i / 8f), V(a * x, 1.1f, -z + 2f * z * i / 8f));
        }
        s.Box(Linen, V(0f, 0.44f, 0f), V(x - 0.03f, 0.06f, z - 0.03f), 0.03f);
        s.Box(Sheet, V(-0.43f, 0.53f, 0f), V(0.12f, 0.04f, 0.2f), 0.035f, Quaternion.Euler(0f, 8f, 5f));
        // The blanket lies over something long that is not a child.
        s.Sheet(Sheet, (r, c) =>
        {
            float px = -0.24f + 0.83f * r, pz = -0.31f + 0.62f * c, lump = 0.15f * Mathf.Exp(-Mathf.Pow((pz + 0.04f * Mathf.Sin(px * 7f)) / 0.11f, 2f)) * Mathf.SmoothStep(0f, 1f, (0.55f - px) * 5f), fold = 0.008f * Mathf.Sin(px * 38f + pz * 20f);
            return (V(px, 0.505f + lump + fold, pz), V(-fold * 14f, 1f, pz * lump * 40f).normalized);
        }, 18, 14);
        s.Move(from, V(-0.85f, 0f, 1.72f), Quaternion.Euler(0f, 4f, 0f), 1f);
    }

    static void Wardrobe(Sculpt s)
    {
        int from = s.Count;
        const float w = 0.6f, deep = 0.5f, high = 2.05f;
        Block(s, Dark, -w, -w + 0.03f, 0.08f, high, 0f, deep);
        Block(s, Dark, w - 0.03f, w, 0.08f, high, 0f, deep);
        Block(s, Dark, -w, w, 0.08f, 0.14f, 0f, deep);
        Block(s, Dark, -w - 0.05f, w + 0.05f, high, high + 0.05f, -0.05f, deep);
        Block(s, Dark, -w - 0.02f, w + 0.02f, high + 0.05f, high + 0.12f, -0.02f, deep);
        Flat(s, Void, Vector3.back, V(-w, 0.1f, 0.3f), V(w, 0.1f, 0.3f), V(w, high, 0.3f), V(-w, high, 0.3f));
        foreach (float x in Sides) foreach (float z in new[] { 0.05f, 0.43f }) s.Lathe(Dark, V(x * (w - 0.06f), 0f, z), Vector3.up, 8, H(0.025f, 0f), H(0.045f, 0.05f), H(0.03f, 0.09f));
        // Little coats, and between them two eyes that are not on a coat.
        for (int i = 0; i < 5; i++) s.Lathe((i % 2 == 0 ? Red : Linen).Times(0.35f), V(-0.36f + i * 0.17f, 0.95f, 0.2f), Vector3.up, 7, H(0.09f, 0f), H(0.07f, 0.35f), H(0.075f, 0.62f), H(0.02f, 0.72f));
        foreach (float x in Sides) s.Lathe(Paint.Of("#cfd6c0", 0.6f, 0f, 0.35f), V(0.08f + x * 0.026f, 1.5f, 0.16f), Vector3.back, 8, H(0.011f, 0f), H(0f, 0.007f));
        foreach (float side in Sides)
        {
            Quaternion open = Quaternion.Euler(0f, side > 0f ? -34f : 4f, 0f);
            Vector3 hinge = V(side * (w - 0.01f), 0.14f, 0f);
            void Panel(Paint paint, float x0, float x1, float y0, float y1, float front)
            {
                Vector3 middle = V(-side * (x0 + x1) / 2f, y0, -front / 2f), top = V(-side * (x0 + x1) / 2f, y1, -front / 2f);
                s.Prism(paint, hinge + open * middle, H((x1 - x0) / 2f, front / 2f), hinge + open * middle + (top - middle), H((x1 - x0) / 2f, front / 2f), open);
            }
            Panel(Dark.Times(1.25f), 0f, w - 0.015f, 0f, high - 0.15f, 0.025f);
            Panel(Dark.Times(0.9f), 0.08f, w - 0.1f, 0.1f, 0.8f, 0.034f);
            Panel(Dark.Times(0.9f), 0.08f, w - 0.1f, 0.95f, high - 0.27f, 0.034f);
            s.Lathe(Brass, hinge + open * V(-side * (w - 0.055f), 0.88f, -0.025f), open * Vector3.back, 8, H(0.008f, 0f), H(0.008f, 0.02f), H(0.018f, 0.03f), H(0f, 0.045f));
        }
        s.Move(from, V(1.15f, 0f, 1.66f), Quaternion.identity, 1f);
    }

    static void Toys(Sculpt s)
    {
        for (int i = 0; i < 7; i++)
        {
            Vector3 at = V(1.45f + 0.35f * Own(V(i, 0f, 0f), 1) + (i > 4 ? 0.02f : 0f), i > 4 ? 0.09f : 0f, -1.2f + 0.16f * i - (i > 4 ? 0.7f : 0f));
            Quaternion turn = Quaternion.Euler(0f, 90f * Own(at, 2), 0f);
            s.Box(Paint.Of(new[] { "#6d4a35", "#4c5a4a", "#6a2c26", "#5f573d" }[i % 4], 0.15f), at + Vector3.up * 0.047f, Vector3.one * 0.045f, 0.006f, turn, 1);
            Lean.Stroke(s, Teeth, at + turn * V(-0.02f, 0.02f, -0.0458f), at + turn * V(0f, 0.075f, -0.0458f), turn * Vector3.back, 0.007f);
            Lean.Stroke(s, Teeth, at + turn * V(0.02f, 0.02f, -0.0458f), at + turn * V(0f, 0.075f, -0.0458f), turn * Vector3.back, 0.007f);
        }
        s.Lathe(Red, V(1.75f, 0.11f, 0.95f), V(0.3f, 1f, 0.2f), 18, Enumerable.Range(0, 11).Select(i => H(0.11f * Mathf.Sin(i * Mathf.PI / 10f), -0.11f * Mathf.Cos(i * Mathf.PI / 10f))).ToArray());
        // A stool on which nobody of our size could sit.
        foreach (float x in Sides) foreach (float z in Sides) s.Beam(Dark, V(0.35f + x * 0.2f, 0f, -1.45f + z * 0.2f), V(0.35f + x * 0.15f, 0.5f, -1.45f + z * 0.15f), 0.022f, 0.022f);
        s.Lathe(TableWood, V(0.35f, 0.5f, -1.45f), Vector3.up, 24, H(0.2f, 0f), H(0.215f, 0.015f), H(0.215f, 0.04f), H(0.2f, 0.05f), H(0f, 0.045f));
        // The chest below the shelf of dolls.
        Block(s, Dark, 2.05f, HalfX, 0.06f, 1.02f, -0.75f, 0.75f);
        Block(s, Dark.Times(1.2f), 2f, HalfX, 1.02f, 1.06f, -0.79f, 0.79f);
        for (int row = 0; row < 3; row++)
            foreach (float z in Sides)
            {
                float pulled = row == 1 && z > 0f ? 0.09f : 0f;
                Block(s, Dark.Times(1.45f), 2.03f - pulled, 2.06f, 0.1f + row * 0.31f, 0.38f + row * 0.31f, z * 0.37f - 0.34f, z * 0.37f + 0.34f);
                s.Lathe(Brass, V(2.03f - pulled, 0.24f + row * 0.31f, z * 0.37f), Vector3.left, 10, H(0.01f, 0f), H(0.01f, 0.015f), H(0.024f, 0.028f), H(0f, 0.042f));
            }
    }

    // ---- The night

    static void Window(Sculpt s)
    {
        WallFace f = Walls()[3];
        const float u = -0.1f, half = 0.62f, low = 0.95f, top = 2.25f;
        Flat(s, Paint.Of("#0c1526", 0.1f, 0f, 0.9f), f, u - half, u + half, low, top, 0.006f);
        for (int i = 0; i < 26; i++)
        {
            float a = R(u - half, u + half), b = R(low, top), size = R(0.0015f, 0.004f);
            Flat(s, Paint.Of("#c8d4ff", 0f, 0f, 1.6f), f, a - size, a + size, b - size, b + size, 0.008f);
        }
        // Bare branches that almost are fingers.
        Paint tree = Paint.Of("#020305", 0f);
        void Branch(Vector2 at, float way, float length, float thick)
        {
            Vector2 end = at + H(Mathf.Cos(way), Mathf.Sin(way)) * length;
            if (end.x < u - half || end.x > u + half || end.y > top || thick < 0.002f) return;
            Vector2 across = H(-Mathf.Sin(way), Mathf.Cos(way)) * thick;
            Flat(s, tree, f.Out, f.At(at.x - across.x, at.y - across.y, 0.014f), f.At(at.x + across.x, at.y + across.y, 0.014f), f.At(end.x + across.x * 0.6f, end.y + across.y * 0.6f, 0.014f), f.At(end.x - across.x * 0.6f, end.y - across.y * 0.6f, 0.014f));
            Branch(end, way + R(0.15f, 0.6f), length * R(0.6f, 0.9f), thick * 0.6f);
            Branch(end, way - R(0.15f, 0.7f), length * R(0.6f, 0.9f), thick * 0.6f);
        }
        Branch(H(u - 0.5f, low), 1.35f, 0.34f, 0.03f);
        Branch(H(u + 0.42f, low), 1.8f, 0.24f, 0.02f);
        foreach (float x in Sides) Block(s, f, Paintwork, u + x * half - 0.04f, u + x * half + 0.04f, low - 0.06f, top + 0.05f, 0.06f);
        Block(s, f, Paintwork, u - half - 0.04f, u + half + 0.04f, top, top + 0.08f, 0.06f);
        Block(s, f, Paintwork, u - half - 0.1f, u + half + 0.1f, low - 0.06f, low, 0.14f);
        Block(s, f, Paintwork, u - 0.02f, u + 0.02f, low, top, 0.035f);
        foreach (float v in new[] { 1.38f, 1.82f }) Block(s, f, Paintwork, u - half, u + half, v - 0.014f, v + 0.014f, 0.032f);
        s.Tube(Iron, 0.012f, 7, f.At(u - 0.95f, 2.36f, 0.1f), f.At(u + 0.95f, 2.36f, 0.1f));
        foreach (float x in Sides)
            s.Sheet(Sheet.Times(0.6f), (r, c) =>
            {
                // Tied in the middle, with a torn hem.
                float narrow = 0.5f + 0.5f * Mathf.Abs(Mathf.Cos(Mathf.PI * Mathf.Clamp01(r * 1.1f))), wave = c * 34f;
                float at = u + x * (half + 0.28f - c * 0.44f * narrow), v = 2.36f - r * (1.62f - 0.12f * Mathf.Abs(Mathf.Sin(c * 9f)));
                return (f.At(at, v, 0.1f + 0.028f * Mathf.Sin(wave)), (f.Out - f.Right * (x * -0.8f * Mathf.Cos(wave))).normalized);
            }, 12, 28);
    }

    // Seas in the places where eyes and a mouth would be.
    static void Moon(Sculpt s)
    {
        WallFace f = Walls()[3];
        Vector3 at = f.At(0.16f, 1.95f, 0.01f);
        Paint light = Paint.Of("#cfdcf5", 0f, 0f, 2.6f), sea = Paint.Of("#8fa0c4", 0f, 0f, 1.5f);
        s.Lathe(Paint.Of("#2a3a5c", 0f, 0f, 1f), at - f.Out * 0.002f, f.Out, 36, H(0.2f, 0f), H(0f, 0.0005f));
        s.Lathe(light, at, f.Out, 36, H(0.13f, 0f), H(0f, 0.001f));
        void Sea(float u, float v, float size) => s.Lathe(sea, at + f.Right * u + f.Up * v, f.Out, 14, H(size, 0f), H(size * 0.98f, 0.0016f), H(0f, 0.002f));
        Sea(-0.045f, 0.035f, 0.021f);
        Sea(0.04f, 0.045f, 0.027f);
        for (int i = 0; i < 7; i++) Sea(-0.065f + i * 0.022f, -0.05f - 0.018f * Mathf.Sin(i * Mathf.PI / 6f), 0.014f);
    }
}
