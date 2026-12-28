using System.Collections.Generic;
using UnityEngine;

// Somebody made of loose parts is torn in two at this moment, from his crown down: every part in the middle is cut along the plane and gets flesh where it was cut. After that he does not move by himself any more.
public class LordHalves
{
    static readonly Color Raw = new Color(0.2f, 0.012f, 0.01f), Deep = new Color(0.045f, 0.002f, 0.003f);

    // The second one is on the side that the plane looks to.
    public readonly Transform[] Sides = new Transform[2];
    readonly List<Mesh> made = new List<Mesh>();

    public LordHalves(Transform body, Plane cut, Vector3 middle, Transform on)
    {
        for (int i = 0; i < 2; i++)
        {
            Sides[i] = new GameObject("Half").transform;
            Sides[i].SetPositionAndRotation(middle, body.rotation);
            Sides[i].SetParent(on, true);
        }
        foreach (MeshFilter part in body.GetComponentsInChildren<MeshFilter>())
        {
            var drawn = part.GetComponent<MeshRenderer>();
            if (drawn == null || !drawn.enabled || (drawn.renderingLayerMask & DemonLook.Own) == 0) continue;
            Transform at = part.transform;
            Cut(part.sharedMesh, at, new Plane(at.InverseTransformDirection(cut.normal), at.InverseTransformPoint(cut.ClosestPointOnPlane(at.position))), drawn);
        }
    }

    public void Gone()
    {
        foreach (Mesh mesh in made) Object.Destroy(mesh);
        foreach (Transform side in Sides) Object.Destroy(side.gameObject);
    }

    class Skin
    {
        public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<Vector4> Surfaces = new List<Vector4>();
        public readonly List<int> Triangles = new List<int>();

        public int Add(Vector3 point, Vector3 normal, Color color, Vector4 surface)
        {
            Points.Add(point);
            Normals.Add(normal);
            Colors.Add(color);
            Surfaces.Add(surface);
            return Points.Count - 1;
        }
    }

    void Cut(Mesh mesh, Transform at, Plane plane, MeshRenderer like)
    {
        Vector3 size = mesh.bounds.extents, way = plane.normal;
        float reach = Mathf.Abs(way.x) * size.x + Mathf.Abs(way.y) * size.y + Mathf.Abs(way.z) * size.z, off = plane.GetDistanceToPoint(mesh.bounds.center);
        if (Mathf.Abs(off) > reach)
        {
            Put(Object.Instantiate(mesh), off > 0f ? 1 : 0, at, like);
            return;
        }
        Vector3[] points = mesh.vertices, normals = mesh.normals;
        Color[] colors = mesh.colors;
        var surfaces = new List<Vector4>();
        mesh.GetUVs(0, surfaces);
        int[] triangles = mesh.triangles;
        var skins = new[] { new Skin(), new Skin() };
        var maps = new[] { new int[points.Length], new int[points.Length] };
        float[] far = System.Array.ConvertAll(points, plane.GetDistanceToPoint);
        // The edge of the wound, two points for every triangle that was cut.
        var edge = new List<Vector3>();
        int Keep(int side, int i)
        {
            if (maps[side][i] == 0) maps[side][i] = skins[side].Add(points[i], normals[i], colors[i], surfaces[i]) + 1;
            return maps[side][i] - 1;
        }
        int Between(int side, int a, int b, float t) => skins[side].Add(Vector3.Lerp(points[a], points[b], t), Vector3.Lerp(normals[a], normals[b], t).normalized, Color.Lerp(colors[a], Raw, 0.7f), surfaces[a]);
        for (int t = 0; t < triangles.Length; t += 3)
        {
            int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2], over = (far[a] > 0f ? 1 : 0) + (far[b] > 0f ? 1 : 0) + (far[c] > 0f ? 1 : 0);
            if (over is 0 or 3)
            {
                int side = over / 3;
                skins[side].Triangles.AddRange(new[] { Keep(side, a), Keep(side, b), Keep(side, c) });
                continue;
            }
            // The one that is alone on its side comes first.
            while (far[a] > 0f != (over == 1)) (a, b, c) = (b, c, a);
            float ab = far[a] / (far[a] - far[b]), ac = far[a] / (far[a] - far[c]);
            int one = over == 1 ? 1 : 0, two = 1 - one;
            skins[one].Triangles.AddRange(new[] { Keep(one, a), Between(one, a, b, ab), Between(one, a, c, ac) });
            int from = Between(two, b, a, 1f - ab), to = Between(two, c, a, 1f - ac);
            skins[two].Triangles.AddRange(new[] { from, Keep(two, b), Keep(two, c), from, Keep(two, c), to });
            edge.Add(Vector3.Lerp(points[a], points[b], ab));
            edge.Add(Vector3.Lerp(points[a], points[c], ac));
        }
        if (edge.Count > 0) Close(skins, edge, way, surfaces[0]);
        for (int side = 0; side < 2; side++)
        {
            if (skins[side].Triangles.Count == 0) continue;
            var half = new Mesh { indexFormat = mesh.indexFormat };
            half.SetVertices(skins[side].Points);
            half.SetNormals(skins[side].Normals);
            half.SetColors(skins[side].Colors);
            half.SetUVs(0, skins[side].Surfaces);
            half.SetTriangles(skins[side].Triangles, 0);
            Put(half, side, at, like);
        }
    }

    // Wet meat over the whole wound, darker towards its middle.
    static void Close(Skin[] skins, List<Vector3> edge, Vector3 way, Vector4 surface)
    {
        Vector3 middle = Vector3.zero;
        foreach (Vector3 point in edge) middle += point / edge.Count;
        surface.x = 0.85f;
        for (int side = 0; side < 2; side++)
        {
            Vector3 normal = side == 1 ? -way : way;
            int center = skins[side].Add(middle - normal * 0.012f, normal, Deep, surface);
            for (int i = 0; i < edge.Count; i += 2)
            {
                int a = skins[side].Add(edge[i], normal, Raw, surface), b = skins[side].Add(edge[i + 1], normal, Raw, surface);
                bool isRight = Vector3.Dot(Vector3.Cross(edge[i] - middle, edge[i + 1] - middle), normal) > 0f;
                skins[side].Triangles.AddRange(isRight ? new[] { center, a, b } : new[] { center, b, a });
            }
        }
    }

    void Put(Mesh mesh, int side, Transform at, MeshRenderer like)
    {
        made.Add(mesh);
        mesh.RecalculateBounds();
        var part = new GameObject(like.name);
        part.transform.SetPositionAndRotation(at.position, at.rotation);
        part.transform.localScale = at.lossyScale;
        part.transform.SetParent(Sides[side], true);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        var drawn = part.AddComponent<MeshRenderer>();
        (drawn.sharedMaterials, drawn.renderingLayerMask, drawn.shadowCastingMode) = (like.sharedMaterials, like.renderingLayerMask, like.shadowCastingMode);
    }
}
