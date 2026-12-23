using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

// Which meshes cross the way from the eye through the open front door, and at what depth.
public static class WhatFloats
{
    public static string Find(float at)
    {
        var opening = Object.FindAnyObjectByType<Opening>();
        opening.Show(at);
        Camera eye = opening.Eye;
        var log = new StringBuilder($"eye {eye.transform.position}\n");
        var rays = new List<(string, Ray)>();
        // From the picture of 64 s: the stones beside the clock.
        foreach (var (x, y) in new[] { (1435f, 175f), (1370f, 150f), (1392f, 210f), (1550f, 220f), (1450f, 280f) }) rays.Add(($"{x},{y}", eye.ViewportPointToRay(new Vector3((x - 960f) / 960f, 1f - y / 540f, 0f))));
        foreach (MeshFilter part in Object.FindObjectsByType<MeshFilter>())
        {
            if (part.sharedMesh == null || !part.GetComponent<Renderer>() || !part.GetComponent<Renderer>().enabled) continue;
            Bounds b = part.GetComponent<Renderer>().bounds;
            if (!rays.Any(r => b.IntersectRay(r.Item2)) || b.min.z > 25f) continue;
            Vector3[] points = part.sharedMesh.vertices; int[] tris = part.sharedMesh.triangles;
            Matrix4x4 to = part.transform.worldToLocalMatrix;
            foreach (var (name, ray) in rays)
            {
                Vector3 from = to.MultiplyPoint3x4(ray.origin), way = to.MultiplyVector(ray.direction);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    Vector3 a = points[tris[i]], e1 = points[tris[i + 1]] - a, e2 = points[tris[i + 2]] - a, p = Vector3.Cross(way, e2);
                    float d = Vector3.Dot(e1, p); if (Mathf.Abs(d) < 1e-9f) continue;
                    Vector3 t = from - a; float u = Vector3.Dot(t, p) / d; if (u < 0f || u > 1f) continue;
                    Vector3 q = Vector3.Cross(t, e1); float v = Vector3.Dot(way, q) / d; if (v < 0f || u + v > 1f) continue;
                    float far = Vector3.Dot(e2, q) / d; if (far < 0.1f || far > 60f) continue;
                    log.AppendLine($"{name}: {far:0.0} m {part.transform.parent?.name}/{part.name} at {ray.GetPoint(far)} {(d > 0f ? "front" : "back")}");
                }
            }
        }
        return string.Join("\n", log.ToString().Split('\n').OrderBy(l => l).Take(70));
    }
}
