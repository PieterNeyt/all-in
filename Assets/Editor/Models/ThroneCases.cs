using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Stonework;
using static ThroneThings;

// The crown jewels, under glass: walnuts, Christmas baubles and cannonballs.
public static class ThroneCases
{
    const string ClearPath = "Assets/Models/Clear glass.mat";
    // Where the velvet lies.
    const float Tray = 0.833f;

    static readonly Paint Shell = Paint.Of("#8a5a30", 0.3f).With(Pattern.Leather, "#4a2c14", 1.4f), Pane = Paint.Of("#ffffff");
    static readonly Paint[] Baubles = { Paint.Of("#c01424", 0.92f, 0.5f), Paint.Of("#1c48c0", 0.92f, 0.5f), Paint.Of("#d8a030", 0.92f, 0.7f), Paint.Of("#1c8a4a", 0.92f, 0.5f), Paint.Of("#b8bcc8", 0.94f, 0.8f) };

    public static GameObject[] All() => new[] { Case(WalnutsName, Walnuts), Case(BaublesName, Hung), Case(BallsName, Cannonballs) };

    static Material Clear()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(ClearPath);
        if (material != null) return material;
        material = new Material(Shader.Find("All In/Clear glass"));
        AssetDatabase.CreateAsset(material, ClearPath);
        return material;
    }

    static GameObject Case(string name, Action<Sculpt> inside)
    {
        var model = new Model(name);
        var s = new Sculpt();
        const float h = 0.55f, deep = 0.6f, table = 0.82f, top = 1.3f;
        foreach (float side in Sides)
            foreach (float z in new[] { 0.05f, deep - 0.05f })
            {
                s.Lathe(Wood, V(side * (h - 0.05f), 0f, z), Vector3.up, 12, H(0.025f, 0f), H(0.042f, 0.03f), H(0.03f, 0.08f), H(0.03f, 0.13f), H(0.045f, 0.2f), H(0.034f, 0.34f), H(0.045f, 0.48f), H(0.045f, 0.56f));
                s.Lathe(Gold, V(side * (h - 0.05f), 0f, z), Vector3.up, 12, H(0.046f, 0.2f), H(0.05f, 0.215f), H(0.046f, 0.23f));
            }
        // A board just above the floor, and what holds the drawer.
        Joinery.Board(s, Wood, -h + 0.03f, h - 0.03f, 0.1f, 0.12f, 0.03f, deep - 0.03f);
        Joinery.Board(s, Wood, -h, h, 0.56f, 0.585f, 0f, deep);
        Joinery.Board(s, Wood, -h, h, 0.585f, 0.76f, 0f, 0.03f);
        foreach (float side in Sides)
        {
            Joinery.Board(s, Wood, side < 0f ? -h : 0.27f, side < 0f ? -0.27f : h, 0.585f, 0.76f, 0.03f, deep);
            for (int i = 0; i < 2; i++) Leaves(s, V(side * 0.32f, 0.63f + i * 0.085f, deep + 0.002f), V(side * 0.5f, 0.63f + i * 0.085f, deep + 0.002f), Vector3.forward, 0.05f);
        }
        Joinery.Board(s, Wood, -h - 0.015f, h + 0.015f, 0.76f, table - 0.02f, 0f, deep + 0.015f);
        s.Box(Velvet, V(0f, table - 0.01f, deep / 2f), V(h - 0.03f, 0.022f, deep / 2f - 0.03f), 0.014f);
        // Brass along every edge of the glass.
        const float a = h - 0.012f, z0 = 0.014f, z1 = deep - 0.014f;
        foreach (float side in Sides)
        {
            foreach (float z in new[] { z0, z1 }) s.Box(Gold, V(side * a, (table + top) / 2f, z), V(0.009f, (top - table) / 2f, 0.009f), 0.003f);
            s.Box(Gold, V(side * a, top, deep / 2f), V(0.011f, 0.011f, deep / 2f), 0.003f);
        }
        foreach (float z in new[] { z0, z1 }) s.Box(Gold, V(0f, top, z), V(h, 0.011f, 0.011f), 0.003f);
        // A plate that promises something else.
        s.Box(Gold, V(0f, 0.782f, deep + 0.017f), V(0.2f, 0.02f, 0.005f), 0.003f);
        Ironwork.Write(s, Paint.Of("#1a100a", 0.3f), "CROWN JEWELS", V(0f, 0.782f, deep + 0.022f), Vector3.forward, Vector3.up, 0.024f, 0.0022f);
        inside(s);
        Filth.Cobweb(s, V(-0.4f, 0.42f, 0.4f), V(-0.5f, 0.56f, 0.5f), V(-0.2f, 0.56f, 0.45f), V(-0.5f, 0.25f, 0.55f), V(-0.5f, 0.45f, 0.1f));
        model.Part("Case", null, Vector3.zero, s);

        var drawer = new Sculpt();
        const float d = 0.5f;
        Joinery.Board(drawer, Wood, -0.255f, 0.255f, 0f, 0.012f, 0f, d);
        Joinery.Board(drawer, Wood, -0.255f, 0.255f, 0.012f, 0.13f, 0f, 0.012f);
        foreach (float side in Sides) Joinery.Board(drawer, Wood, side < 0f ? -0.255f : 0.243f, side < 0f ? -0.243f : 0.255f, 0.012f, 0.13f, 0.012f, d);
        Joinery.Board(drawer, Wood.Times(1.2f), -0.262f, 0.262f, -0.012f, 0.148f, d, d + 0.02f);
        Joinery.Pull(drawer, Gold, V(0f, 0.068f, d + 0.02f), 0.026f);
        model.Part("Drawer", null, V(0f, 0.6f, 0.085f), drawer);

        var glass = new Sculpt();
        Flat(glass, Pane, Vector3.up, V(-a, top, z0), V(a, top, z0), V(a, top, z1), V(-a, top, z1));
        foreach (float z in new[] { z0, z1 }) Flat(glass, Pane, Vector3.forward * (z - 0.1f), V(-a, table, z), V(a, table, z), V(a, top, z), V(-a, top, z));
        foreach (float side in Sides) Flat(glass, Pane, Vector3.right * side, V(side * a, table, z0), V(side * a, table, z1), V(side * a, top, z1), V(side * a, top, z0));
        Transform panes = model.Part("Panes", null, Vector3.zero, glass);
        _ = model.Root;
        var look = panes.GetComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (Clear(), UnityEngine.Rendering.ShadowCastingMode.Off);
        return model.Save();
    }

    // A little golden stand with a cushion, for the best piece.
    static Vector3 Honoured(Sculpt s)
    {
        s.Lathe(Gold, V(0f, 0.83f, 0.3f), Vector3.up, 16, H(0.1f, 0f), H(0.1f, 0.012f), H(0.03f, 0.03f), H(0.024f, 0.08f), H(0.05f, 0.1f), H(0.11f, 0.115f));
        s.Box(Silk, V(0f, 0.965f, 0.3f), V(0.12f, 0.026f, 0.12f), 0.024f);
        return V(0f, 0.985f, 0.3f);
    }

    // Beside the stand, and none in another.
    static List<Vector3> Around(int count, float least, int what)
    {
        var all = new List<Vector3>();
        for (int i = 0; i < 400 && all.Count < count; i++)
        {
            Vector3 at = V(Mathf.Lerp(-0.45f, 0.45f, Own(V(i, 0f, 0f), what)), Tray, Mathf.Lerp(0.1f, 0.5f, Own(V(i, 1f, 0f), what)));
            if ((at - V(0f, Tray, 0.3f)).magnitude > 0.1f + least && all.All(o => (o - at).magnitude > 2f * least)) all.Add(at);
        }
        return all;
    }

    static void Nut(Sculpt s, Vector3 at, float r, Quaternion turn)
    {
        int first = s.Count;
        HallFurniture.Soft(s, Shell, 13, 19, (up, c) =>
        {
            float angle = -c * 2f * Mathf.PI, v = Mathf.Clamp(up, 0.01f, 0.99f) * Mathf.PI, seam = Mathf.Exp(-Mathf.Pow(Mathf.Sin(angle) * 6f, 2f)), bump = 0.05f * Mathf.Sin(angle * 5f + v * 3f) * Mathf.Sin(v * 6f + angle * 2f);
            float wide = Mathf.Sin(v) * r * (1f + 0.1f * seam + bump);
            return V(Mathf.Cos(angle) * wide, -Mathf.Cos(v) * r * 1.22f, Mathf.Sin(angle) * wide * 0.95f);
        }, (up, c) => 0.8f + 0.35f * Mathf.Abs(Mathf.Sin(c * 31f + up * 17f)));
        s.Move(first, at, turn, 1f);
    }

    static void Walnuts(Sculpt s)
    {
        Nut(s, Honoured(s) + Vector3.up * 0.042f, 0.045f, Quaternion.Euler(0f, 25f, 0f));
        int i = 0;
        foreach (Vector3 at in Around(15, 0.04f, 450)) Nut(s, at + Vector3.up * 0.03f, 0.03f + 0.008f * Own(at, 451), Quaternion.Euler(80f, i++ * 77f, 0f));
    }

    static void Hung(Sculpt s)
    {
        void Ball(Vector3 at, float r, Paint paint, Paint band, Quaternion turn)
        {
            int first = s.Count;
            Orb(s, paint, Vector3.zero, r, 20);
            s.Lathe(Gold, Vector3.zero, Vector3.up, 10, H(r * 0.24f, r * 0.94f), H(r * 0.24f, r * 1.16f), H(0f, r * 1.18f));
            Ironwork.Hoop(s, Gold, V(0f, r * 1.32f, 0f), Vector3.right, r * 0.15f, r * 0.03f, 10, 4);
            s.Lathe(band, Vector3.zero, Vector3.up, 20, H(r * 0.985f, -r * 0.16f), H(r * 1.02f, 0f), H(r * 0.985f, r * 0.16f));
            s.Move(first, at, turn, 1f);
        }
        Ball(Honoured(s) + Vector3.up * 0.075f, 0.075f, Baubles[0], Baubles[2], Quaternion.Euler(0f, 0f, 14f));
        int i = 0;
        foreach (Vector3 at in Around(9, 0.055f, 452))
        {
            i++;
            Ball(at + Vector3.up * 0.05f, 0.052f, Baubles[i % 5], Baubles[(i + 2) % 5], Quaternion.Euler(70f + 20f * Own(at, 453), i * 63f, 0f));
        }
    }

    static void Cannonballs(Sculpt s)
    {
        const float r = 0.062f;
        Orb(s, Iron, Honoured(s) + Vector3.up * 0.08f, 0.085f, 20);
        // On both sides three, and one on top.
        foreach (float side in Sides)
            foreach ((float x, float y, float z) in new[] { (-1f, 0f, -0.58f), (1f, 0f, -0.58f), (0f, 0f, 1.15f), (0f, 1.63f, 0f) })
                Orb(s, Iron.Times(0.9f + 0.2f * Own(V(x, y, side), 454)), V(side * 0.33f + x * r, Tray + r + y * r, 0.3f + z * r), r, 18);
    }
}
