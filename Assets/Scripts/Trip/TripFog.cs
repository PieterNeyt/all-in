using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// What stands behind a room that is torn open: a ball of dark mist with some purple in it, far around you.
public class TripFog
{
    // Further out than TripFold.hlsl folds.
    const float Radius = 34f;
    const int Rings = 20, Sides = 40;

    readonly Mesh ball;
    readonly Material clay;

    public TripFog(Material clay)
    {
        this.clay = clay;
        var corners = new List<Vector3>();
        var normals = new List<Vector3>();
        var colors = new List<Color>();
        var surfaces = new List<Vector4>();
        var order = new List<int>();
        for (int r = 0; r <= Rings; r++)
            for (int i = 0; i <= Sides; i++)
            {
                Vector3 way = Quaternion.Euler(r * 180f / Rings - 90f, i * 360f / Sides, 0f) * Vector3.forward;
                float cloud = Mathf.PerlinNoise(way.x * 2.3f + way.y * 1.7f + 7f, way.z * 2.3f - way.y * 1.1f + 3f), thick = Mathf.PerlinNoise(way.x * 5f + 20f, way.z * 5f + way.y * 4f + 9f);
                float mist = Mathf.SmoothStep(0.3f, 0.85f, cloud * 0.7f + thick * 0.3f) * Mathf.Lerp(1f, 0.45f, Mathf.Abs(way.y));
                corners.Add(way * Radius);
                normals.Add(-way);
                colors.Add(Color.Lerp(new Color(0.0035f, 0.002f, 0.006f), new Color(0.034f, 0.011f, 0.055f), mist));
                surfaces.Add(new Vector4(0f, 0f, 3f, 1f));
                if (r == Rings || i == Sides) continue;
                int a = r * (Sides + 1) + i, b = a + Sides + 1;
                order.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }
        ball = new Mesh { name = "Trip fog" };
        ball.SetVertices(corners);
        ball.SetNormals(normals);
        ball.SetColors(colors);
        ball.SetUVs(0, surfaces);
        ball.SetUVs(2, new List<Vector4>(new Vector4[corners.Count]));
        ball.SetTriangles(order, 0);
        // Whichever way it is wound, it is seen from the inside.
        Vector3 out0 = Vector3.Cross(corners[order[Sides * 60 + 1]] - corners[order[Sides * 60]], corners[order[Sides * 60 + 2]] - corners[order[Sides * 60]]);
        if (Vector3.Dot(out0, corners[order[Sides * 60]]) > 0f)
        {
            order.Reverse();
            ball.SetTriangles(order, 0);
        }
    }

    public void Draw(Camera view, float t)
    {
        var how = new RenderParams(clay) { camera = view, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
        Graphics.RenderMesh(how, ball, 0, Matrix4x4.TRS(view.transform.position, Quaternion.Euler(0f, t * 4f, 0f), Vector3.one));
    }

    public void Gone() => Object.DestroyImmediate(ball);
}
