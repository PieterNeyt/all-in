using System.Collections.Generic;
using UnityEngine;

// A bow of red ribbon at the handle of a door: whoever hung it there knows that the room behind it is done.
public static class DoorRibbon
{
    // How far from the hinge the handle is, as a part of the leaf, for one leaf and for two.
    const float Single = 0.92f, Double = 0.84f, High = 1.1f;
    static readonly Color Bright = new Color(0.4f, 0.018f, 0.03f), Deep = new Color(0.16f, 0.006f, 0.014f);

    static Mesh mesh;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => mesh = null;

    // On the side of the room the door belongs to; it swings along with the leaf.
    public static GameObject Hang(Door door)
    {
        Transform leaf = door.Leaves[0];
        var solid = leaf.GetComponent<BoxCollider>();
        var bow = new GameObject("Ribbon", typeof(MeshFilter), typeof(MeshRenderer));
        bow.transform.SetParent(leaf, false);
        float free = solid.center.x + Mathf.Sign(solid.center.x) * solid.size.x / 2f;
        bow.transform.localPosition = new Vector3(free * (door.Leaves.Length == 1 ? Single : Double), High, solid.center.z - solid.size.z / 2f);
        if (mesh == null) mesh = Make();
        bow.GetComponent<MeshFilter>().sharedMesh = mesh;
        bow.GetComponent<MeshRenderer>().sharedMaterial = leaf.GetComponentInChildren<MeshRenderer>().sharedMaterial;
        bow.SetActive(false);
        return bow;
    }

    static Mesh Make()
    {
        var points = new List<Vector3>();
        var colors = new List<Color>();
        Shape(points, colors);
        // The channels of the clay: a little gloss, and a little glow of its own, because corridors are dark.
        var surfaces = new Vector4[points.Count];
        var triangles = new int[points.Count];
        for (int i = 0; i < surfaces.Length; i++) (surfaces[i], triangles[i]) = (new Vector4(0.3f, 0f, 0.1f, 1f), i);
        var made = new Mesh { name = "Ribbon" };
        made.SetVertices(points);
        made.SetColors(colors);
        made.SetUVs(0, surfaces);
        made.SetUVs(2, new Vector4[points.Count]);
        made.SetTriangles(triangles, 0);
        made.RecalculateNormals();
        made.RecalculateBounds();
        return made;
    }

    // Seen from -z: two loops, two tails that wave, and the knot over them. Three points for every face, so that the folds stay folds.
    static void Shape(List<Vector3> points, List<Color> colors)
    {
        void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            points.AddRange(Vector3.Cross(b - a, c - a).z > 0f ? new[] { a, c, b } : new[] { a, b, c });
            colors.AddRange(new[] { color, color, color });
        }
        void Band(Vector3[] one, Vector3[] other, Color color)
        {
            for (int i = 0; i < one.Length - 1; i++)
            {
                Face(one[i], one[i + 1], other[i + 1], color);
                Face(one[i], other[i + 1], other[i], color);
            }
        }
        foreach (float side in new[] { -1f, 1f })
        {
            // No two loops are the same size.
            float size = side < 0f ? 1f : 0.88f;
            const int around = 12, folds = 6;
            var outer = new Vector3[around + 1];
            var inner = new Vector3[around + 1];
            for (int i = 0; i <= around; i++)
            {
                // A drop that lies on its side, with the point in the knot.
                float a = i * 2f * Mathf.PI / around, x = (1f - Mathf.Cos(a)) * 0.5f, y = Mathf.Sin(a) * Mathf.Sqrt(x);
                outer[i] = new Vector3(side * x * 0.19f, y * 0.085f + x * 0.03f, -0.012f - 0.028f * x) * size;
                inner[i] = new Vector3(side * (0.035f + x * 0.115f), y * 0.04f + x * 0.03f, -0.006f - 0.012f * x) * size;
            }
            Band(outer, inner, Bright);
            for (int i = 1; i < around; i++) Face(inner[0], inner[i], inner[i + 1], Deep);

            var left = new Vector3[folds + 1];
            var right = new Vector3[folds + 1];
            float length = side < 0f ? 0.46f : 0.38f;
            for (int i = 0; i <= folds; i++)
            {
                float t = i / (float)folds, wide = Mathf.Lerp(0.018f, 0.036f, t), x = side * (0.012f + 0.075f * t + 0.012f * Mathf.Sin(t * 7f)), z = -0.008f - 0.014f * (1f + Mathf.Sin(t * 9f + side)) * t;
                // Cut slantwise at the end.
                float cut = i == folds ? 0.035f : 0f;
                left[i] = new Vector3(x - wide, -length * t - (side < 0f ? cut : 0f), z);
                right[i] = new Vector3(x + wide, -length * t - (side > 0f ? cut : 0f), z - 0.006f * Mathf.Cos(t * 9f));
            }
            Band(left, right, Color.Lerp(Bright, Deep, side < 0f ? 0.1f : 0.35f));
        }
        const int corners = 8;
        Vector3 Edge(int i) => new Vector3(Mathf.Cos(i * 2f * Mathf.PI / corners) * 0.028f, Mathf.Sin(i * 2f * Mathf.PI / corners) * 0.034f, -0.02f);
        for (int i = 0; i < corners; i++) Face(new Vector3(0f, 0f, -0.045f), Edge(i), Edge(i + 1), Color.Lerp(Bright, Deep, 0.2f));
    }
}
