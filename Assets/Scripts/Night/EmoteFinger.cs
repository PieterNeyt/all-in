using System;
using System.Collections.Generic;
using UnityEngine;

// The middle finger of the left fist, or the thumb of the right one. The fist of the model has all five folded: that one is pressed flat in a copy, and a straight one slides out.
public class EmoteFinger
{
    const int Around = 12;
    // Along the finger, and how thick it is there, in metres on the model. A little longer than the others, so that nobody misses it.
    static readonly Vector2[] Middle = { new Vector2(0f, 0.0124f), new Vector2(0.042f, 0.012f), new Vector2(0.056f, 0.0138f), new Vector2(0.07f, 0.012f), new Vector2(0.095f, 0.0112f), new Vector2(0.104f, 0.0094f), new Vector2(0.1095f, 0.0056f), new Vector2(0.111f, 0f) };
    static readonly Vector2[] Thumb = { new Vector2(0f, 0.0165f), new Vector2(0.024f, 0.0138f), new Vector2(0.034f, 0.0145f), new Vector2(0.052f, 0.0128f), new Vector2(0.062f, 0.0098f), new Vector2(0.067f, 0.0055f), new Vector2(0.068f, 0f) };

    readonly MeshFilter fist;
    readonly Mesh folded, pressed;
    readonly Transform finger;
    readonly Vector3 comes, stands;

    // Hand 0 is the left one.
    public EmoteFinger(Walker body, int hand)
    {
        float side = Stance.Side(hand);
        bool isThumb = hand == 1;
        fist = body.Arms[hand].End.Find("Fist").GetComponent<MeshFilter>();
        folded = fist.sharedMesh;
        pressed = UnityEngine.Object.Instantiate(folded);
        Vector3[] points = pressed.vertices;
        for (int i = 0; i < points.Length; i++) points[i] = isThumb ? PressThumb(points[i]) : PressMiddle(points[i], side);
        pressed.SetVertices(points);
        Vector3 along = isThumb ? new Vector3(-side * 0.12f, -0.12f, 1f).normalized : new Vector3(0f, -1f, 0f);
        stands = isThumb ? new Vector3(-side * 0.014f, -0.05f, 0.03f) : new Vector3(0f, -0.086f, 0.0115f);
        comes = stands - along * (isThumb ? 0.055f : 0.098f);
        finger = new GameObject("Finger").transform;
        finger.SetParent(fist.transform, false);
        finger.localRotation = Quaternion.FromToRotation(Vector3.up, along);
        finger.gameObject.AddComponent<MeshFilter>().sharedMesh = Make(isThumb ? Thumb : Middle);
        finger.gameObject.AddComponent<MeshRenderer>().sharedMaterial = fist.GetComponent<MeshRenderer>().sharedMaterial;
        finger.gameObject.SetActive(false);
    }

    static Vector3 PressMiddle(Vector3 p, float side) => Mathf.Abs(p.z - 0.0115f) < 0.0108f && p.y < -0.07f && p.x * -side > 0.016f ? new Vector3(-side * 0.016f, p.y, p.z) : p;
    static Vector3 PressThumb(Vector3 p) => new Vector3(p.x, p.y, Mathf.Min(p.z, 0.046f));

    // The skin is that of the knuckles.
    Mesh Make(Vector2[] rings)
    {
        Color[] tints = folded.colors;
        var surfaces = new List<Vector4>();
        var seconds = new List<Vector4>();
        folded.GetUVs(0, surfaces);
        folded.GetUVs(2, seconds);
        int like = Array.FindIndex(folded.vertices, p => p.y < -0.11f);
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();
        for (int r = 0; r < rings.Length; r++)
            for (int k = 0; k < Around; k++)
            {
                float turn = k * 2f * Mathf.PI / Around;
                Vector3 way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                Vector2 before = rings[Mathf.Max(0, r - 1)], after = rings[Mathf.Min(rings.Length - 1, r + 1)];
                points.Add(way * rings[r].y + Vector3.up * rings[r].x);
                normals.Add(rings[r].y == 0f ? Vector3.up : (way * (after.x - before.x) + Vector3.up * (before.y - after.y)).normalized);
                if (r == rings.Length - 1) continue;
                int here = r * Around + k, next = r * Around + (k + 1) % Around;
                triangles.AddRange(new[] { here, here + Around, next, next, here + Around, next + Around });
            }
        var mesh = new Mesh { name = "Finger" };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        if (tints.Length > 0) mesh.SetColors(points.ConvertAll(p => tints[like]));
        if (surfaces.Count > 0) mesh.SetUVs(0, points.ConvertAll(p => surfaces[like]));
        if (seconds.Count > 0) mesh.SetUVs(2, points.ConvertAll(p => seconds[like]));
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // From 0, folded, to 1, up.
    public void Show(float up)
    {
        bool isUp = up > 0f;
        if (finger.gameObject.activeSelf != isUp)
        {
            finger.gameObject.SetActive(isUp);
            fist.sharedMesh = isUp ? pressed : folded;
        }
        if (isUp) finger.localPosition = Vector3.Lerp(comes, stands, up);
    }
}
