using System.Linq;
using UnityEngine;

// The guest book. Origin on the hinge, in the plane of the paper; it is read from -z, with x to the right and y up. "Left" turns shut over y by -180.
public static class GuestbookModel
{
    const float Wide = 0.24f, High = 0.155f, Thick = 0.016f, Board = 0.0035f;

    static readonly Paint Skin = Paint.Of("#4a1218", 0.35f).With(Pattern.Leather, "#22080b", 1.6f), Paper = Paint.Of("#cdbd97", 0.15f), Edge = Paint.Of("#a08c62", 0.12f), Gold = Paint.Of("#a5803a", 0.5f, 0.7f).With(Pattern.Metal, "#5f4a26", 4f), Ribbon = Paint.Of("#7a1a22", 0.3f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static GameObject Build()
    {
        var model = new Model("Guest book");
        model.Part("Right", null, Vector3.zero, Half(1f));
        Transform left = model.Part("Left", null, Vector3.zero, Half(-1f));

        // Round at the back, with four raised bands.
        var spine = new Sculpt();
        const float round = Thick + Board;
        Vector3 Back(float t, float y, float more) => V(Mathf.Cos(t * Mathf.PI) * (round + more), y, Mathf.Sin(t * Mathf.PI) * (round * 0.75f + more));
        spine.Sheet(Skin, (r, c) => (Back(c, Mathf.Lerp(-High - 0.006f, High + 0.006f, r), 0f), V(Mathf.Cos(c * Mathf.PI), 0f, Mathf.Sin(c * Mathf.PI))), 9, 17);
        // Seen from inside when it is open.
        spine.Sheet(Skin, (r, c) => (Back(c, Mathf.Lerp(-High - 0.006f, High + 0.006f, r), -0.002f), V(-Mathf.Cos(c * Mathf.PI), 0f, -Mathf.Sin(c * Mathf.PI))), 2, 17);
        foreach (float y in new[] { -0.11f, -0.045f, 0.045f, 0.11f }) spine.Tube(Gold, Enumerable.Range(0, 17).Select(i => Back(i / 16f, y, 0.0008f)).ToArray(), _ => 0.0032f, 8);
        spine.Tube(Ribbon, new[] { V(0f, High, 0.004f), V(0.004f, 0.02f, -0.0012f), V(0.002f, -High - 0.02f, -0.0012f), V(0.012f, -High - 0.075f, 0.002f) }, _ => 0.0022f, 6);
        model.Part("Spine", null, Vector3.zero, spine);

        // One sheet that turns, a little hollow.
        var leaf = new Sculpt();
        foreach (float side in new[] { -1f, 1f }) leaf.Sheet(Paper, (r, c) => (V(Mathf.Lerp(0.004f, Wide - 0.008f, c), Mathf.Lerp(-High + 0.004f, High - 0.004f, r), -0.002f - 0.014f * Mathf.Sin(c * Mathf.PI) + side * 0.0003f), V(0f, 0f, side)), 3, 13);
        model.Part("Leaf", null, Vector3.zero, leaf);

        // Where the ink comes: a hair above the paper.
        model.Joint("Left page", left, V(-Wide / 2f - 0.004f, 0f, -0.0007f));
        model.Joint("Right page", null, V(Wide / 2f + 0.004f, 0f, -0.0007f));
        return model.Save();
    }

    static Sculpt Half(float side)
    {
        var s = new Sculpt();
        // The paper, a cover that is a little larger, and the edge of the pages in between.
        s.Box(Paper, V(side * Wide / 2f, 0f, Thick / 2f), V(Wide / 2f - 0.004f, High - 0.002f, Thick / 2f), 0.002f, null, 2);
        for (int i = 0; i < 6; i++) s.Box(Edge, V(side * Wide / 2f, 0f, 0.003f + i * 0.0022f), V(Wide / 2f - 0.0035f, High - 0.0014f, 0.0004f), 0.0002f, null, 1);
        s.Box(Skin, V(side * (Wide / 2f + 0.003f), 0f, Thick + Board / 2f), V(Wide / 2f + 0.003f, High + 0.006f, Board / 2f), 0.0016f, null, 2);
        const float outside = Thick + Board;
        foreach (float y in new[] { -1f, 1f })
        {
            // Worn brass on the corners.
            s.Box(Gold, V(side * (Wide - 0.012f), y * (High - 0.013f), outside), V(0.019f, 0.019f, 0.0014f), 0.001f, null, 1);
            s.Lathe(Gold, V(side * (Wide - 0.016f), y * (High - 0.017f), outside), Vector3.forward, 14, new Vector2(0.006f, 0f), new Vector2(0.005f, 0.003f), new Vector2(0f, 0.0045f));
        }
        if (side > 0f) return s;
        // On the front a clock at midnight, with a keyhole in the middle.
        Vector3 middle = V(-Wide / 2f - 0.002f, 0.02f, outside);
        s.Tube(Gold, Enumerable.Range(0, 49).Select(i => middle + V(Mathf.Cos(i / 24f * Mathf.PI), Mathf.Sin(i / 24f * Mathf.PI), 0f) * 0.052f).ToArray(), _ => 0.0022f, 8);
        for (int hour = 0; hour < 12; hour++)
        {
            Vector3 way = V(Mathf.Sin(hour * Mathf.PI / 6f), Mathf.Cos(hour * Mathf.PI / 6f), 0f);
            s.Tube(Gold, 0.0013f, 6, middle + way * (hour % 3 == 0 ? 0.036f : 0.041f), middle + way * 0.046f);
        }
        s.Tube(Gold, new[] { middle, middle + Vector3.up * 0.036f }, t => Mathf.Lerp(0.0024f, 0.001f, t), 8);
        s.Lathe(Gold, middle, Vector3.forward, 18, new Vector2(0.009f, 0f), new Vector2(0.008f, 0.002f), new Vector2(0f, 0.0026f));
        return s;
    }
}
