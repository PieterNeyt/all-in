using UnityEngine;

// Cords in one mesh, moved by hand every frame: a tube around every path. In the places of whatever it hangs under.
public class RopeMesh
{
    public class Cord
    {
        public readonly Vector3[] Path;
        // Half as thick, per point of the path.
        public readonly float[] Wide;
        // From 0 to 1: how pale, where it is worn.
        public readonly float[] Pale;
        public Color Colour;
        public readonly int Around, First;

        public Cord(int rows, int around, int first, Color colour) => (Path, Wide, Pale, Around, First, Colour) = (new Vector3[rows], new float[rows], new float[rows], around, first, colour);
    }

    static readonly Color Fresh = new Color(0.62f, 0.52f, 0.33f);
    const float Groove = 0.55f;

    public readonly Mesh Mesh = new Mesh { name = "Rope" };
    public readonly Cord[] Cords;
    readonly Vector3[] points, normals;
    readonly Color[] colours;

    public RopeMesh((int rows, int around, Color colour)[] cords, Bounds bounds)
    {
        Cords = new Cord[cords.Length];
        int all = 0, corners = 0;
        for (int i = 0; i < cords.Length; i++)
        {
            Cords[i] = new Cord(cords[i].rows, cords[i].around, all, cords[i].colour);
            all += cords[i].rows * cords[i].around;
            corners += (cords[i].rows - 1) * cords[i].around * 6;
        }
        (points, normals, colours) = (new Vector3[all], new Vector3[all], new Color[all]);
        var triangles = new int[corners];
        int at = 0;
        foreach (Cord cord in Cords)
            for (int r = 0; r < cord.Path.Length - 1; r++)
                for (int k = 0; k < cord.Around; k++)
                {
                    int a = cord.First + r * cord.Around + k, b = cord.First + r * cord.Around + (k + 1) % cord.Around, c = a + cord.Around, d = b + cord.Around;
                    (triangles[at], triangles[at + 1], triangles[at + 2], triangles[at + 3], triangles[at + 4], triangles[at + 5]) = (a, b, c, b, d, c);
                    at += 6;
                }
        Mesh.MarkDynamic();
        Mesh.SetVertices(points);
        Mesh.SetNormals(normals);
        Mesh.SetColors(colours);
        // Dull and without a pattern, as Clay.shader reads it.
        var surface = new Vector4[all];
        for (int i = 0; i < all; i++) surface[i] = new Vector4(0.05f, 0f, 0f, 1f);
        Mesh.SetUVs(0, surface);
        Mesh.SetUVs(2, new Vector4[all]);
        Mesh.SetTriangles(triangles, 0);
        Mesh.bounds = bounds;
    }

    public void Show()
    {
        foreach (Cord cord in Cords)
        {
            Vector3[] path = cord.Path;
            int last = path.Length - 1, at = cord.First;
            Vector3 aside = Vector3.zero;
            for (int r = 0; r <= last; r++)
            {
                Vector3 along = (path[Mathf.Min(r + 1, last)] - path[Mathf.Max(r - 1, 0)]).normalized;
                if (r == 0) aside = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up);
                aside = Vector3.ProjectOnPlane(aside, along).normalized;
                Vector3 other = Vector3.Cross(along, aside);
                for (int k = 0; k < cord.Around; k++, at++)
                {
                    float angle = k * 2f * Mathf.PI / cord.Around;
                    normals[at] = aside * Mathf.Cos(angle) + other * Mathf.Sin(angle);
                    points[at] = path[r] + normals[at] * cord.Wide[r];
                    // Every third corner is a groove between two strands, and it winds around.
                    colours[at] = Color.Lerp(cord.Colour, Fresh, cord.Pale[r]) * ((r + k) % 3 == 0 ? Groove : 1f);
                }
            }
        }
        Mesh.SetVertices(points);
        Mesh.SetNormals(normals);
        Mesh.SetColors(colours);
    }
}
