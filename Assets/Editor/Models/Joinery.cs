using System.Linq;
using UnityEngine;
using static Stonework;

// Cheap parts for small furniture.
public static class Joinery
{
    // From corner to corner, 12 triangles.
    public static void Board(Sculpt s, Paint paint, float x0, float x1, float y0, float y1, float z0, float z1) =>
        s.Prism(paint.Times(Mathf.Lerp(0.75f, 1.2f, Own(V(x0, y0, z0 + x1), 1))), V((x0 + x1) / 2f, y0, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f), V((x0 + x1) / 2f, y1, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f));

    public static void Boards(Sculpt s, Paint paint, float x0, float x1, float y0, float y1, float z0, float z1, int count)
    {
        for (int i = 0; i < count; i++) Board(s, paint, Mathf.Lerp(x0, x1, i / (float)count) + 0.002f, Mathf.Lerp(x0, x1, (i + 1f) / count) - 0.002f, y0, y1, z0, z1);
    }

    // To pull at: a ring on a plate, towards +z.
    public static void Pull(Sculpt s, Paint paint, Vector3 at, float size)
    {
        s.Lathe(paint, at, Vector3.forward, 8, H(size * 0.8f, 0f), H(size * 0.7f, 0.006f), H(0.008f, 0.009f), H(0f, 0.02f));
        s.Tube(paint, Enumerable.Range(0, 11).Select(i => at + V(Mathf.Sin(i * Mathf.PI / 5f) * size, -size + Mathf.Cos(i * Mathf.PI / 5f) * size, 0.016f)).ToArray(), _ => 0.005f, 4);
    }

    // An open box: bottom, back and sides.
    public static void Tray(Sculpt s, Paint paint, float half, float high, float deep)
    {
        Board(s, paint, -half, half, 0f, 0.012f, 0f, deep);
        Board(s, paint, -half, half, 0.012f, high, 0f, 0.012f);
        Board(s, paint, -half, -half + 0.012f, 0.012f, high, 0.012f, deep);
        Board(s, paint, half - 0.012f, half, 0.012f, high, 0.012f, deep);
    }
}
