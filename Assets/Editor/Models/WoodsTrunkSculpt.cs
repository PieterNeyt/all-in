using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public partial class Sculpt
{
    public IReadOnlyList<int> Corners => triangles;

    // One pattern for skin, meat and wood, so that they can change into each other without an edge.
    public static readonly Paint Living = Paint.Of("#ffffff").With(Pattern.Skin, "#000000", 1f);

    // Everything from this point on gets its own colour, gloss and glow for every place.
    public void Coat(int from, Func<Vector3, Vector3, (Color color, float gloss, float glow)> how)
    {
        var all = new (Color color, float gloss, float glow)[points.Count];
        for (int i = 0; i < from; i++) all[i] = (colors[i], surfaces[i].x, surfaces[i].z);
        Parallel.For(from, all.Length, i => all[i] = how(points[i], normals[i]));
        Coat(all);
    }

    // The same, one after the other.
    public void Coat((Color color, float gloss, float glow)[] all)
    {
        for (int i = 0; i < all.Length; i++)
        {
            colors[i] = all[i].color;
            surfaces[i] = new Vector4(all[i].gloss, 0f, all[i].glow, 1f);
            seconds[i] = new Vector4(colors[i].r * 0.45f, colors[i].g * 0.45f, colors[i].b * 0.45f, (float)Pattern.Skin);
        }
    }

    // As it was coloured, with one gloss.
    public void Coat(float gloss) => Coat(colors.ConvertAll(c => (c, gloss, 0f)).ToArray());

    // Only the triangles of which every corner may stay.
    public void Keep(Func<Vector3, bool> isKept)
    {
        var left = new List<int>();
        for (int i = 0; i < triangles.Count; i += 3)
            if (isKept(points[triangles[i]]) && isKept(points[triangles[i + 1]]) && isKept(points[triangles[i + 2]])) left.AddRange(new[] { triangles[i], triangles[i + 1], triangles[i + 2] });
        triangles = left;
    }
}
