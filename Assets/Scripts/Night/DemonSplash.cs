using System;
using UnityEngine;

// What flies out of his mouth against your eyes while he screams: flat splats of blood at the sides of the picture, with thin runs that slide down slowly. A mesh right before the camera.
[Serializable]
public class DemonSplash
{
    // The mesh has this many splats; each is a middle, rings around it and a run of two points per row.
    public const int Drops = 16, Around = 26, Rings = 3, Trail = 7, Points = 1 + Around * Rings + Trail * 2;
    // In seconds: over how long they come, and how fast one spreads.
    const float Far = 0.075f, Comes = 0.95f, Hits = 0.045f;

    public MeshFilter Filter;

    Mesh mesh;
    Vector3[] point;

    static float Own(int i, float seed) => Mathf.Repeat(Mathf.Sin(i * 12.9f + seed * 78.2f) * 437.5f, 1f);

    // At the start of the night, because nothing may stutter when he screams.
    public void Prepare()
    {
        mesh = UnityEngine.Object.Instantiate(Filter.sharedMesh);
        mesh.MarkDynamic();
        Filter.sharedMesh = mesh;
        point = new Vector3[Drops * Points];
    }

    // Since is how long ago he screamed; below 0 not yet.
    public void Show(float since, Vector3 eye, Quaternion turn)
    {
        Filter.transform.SetPositionAndRotation(eye, turn);
        for (int i = 0; i < Drops; i++) Stick(i, since);
        mesh.SetVertices(point);
    }

    void Stick(int i, float since)
    {
        float gone = Mathf.Max(0f, since - 0.04f - Comes * i / Drops), lands = Mathf.Clamp01(gone / Hits), large = Own(i, 4f);
        // Left and right in turn; the middle stays free for his eyes and his mouth.
        float side = i % 2 == 0 ? 1f : -1f, size = Mathf.Lerp(0.0011f, 0.0062f, large * large) * lands;
        Vector3 at = new Vector3(side * Mathf.Lerp(0.067f, 0.089f, Own(i, 1f)), Mathf.Lerp(-0.034f, 0.048f, Own(i, 3f)), Far + i * 0.00006f), flew = new Vector3(at.x, at.y, 0f).normalized;
        int k = i * Points;
        point[k++] = at;
        for (int r = 1; r <= Rings; r++)
            for (int a = 0; a < Around; a++)
            {
                float way = a * 2f * Mathf.PI / Around, t = r == 1 ? 0.62f : r == 2 ? 0.88f : 1f;
                var to = new Vector3(Mathf.Sin(way), Mathf.Cos(way), 0f);
                // Round lobes, drawn out the way it flew.
                float along = Mathf.Max(0f, Vector3.Dot(to, flew)), ragged = 0.78f + 0.13f * Mathf.Sin(way * 2f + i) + 0.1f * Mathf.Sin(way * 3f + i * 2.3f) + 0.06f * t * Mathf.Sin(way * 7f + i * 4f) + 0.7f * along * along * along * along;
                point[k++] = at + to * (size * t * ragged);
            }
        // Only the larger ones run, slower and slower.
        float length = 0.06f * large * (1f - Mathf.Exp(-0.9f * Mathf.Max(0f, gone - 0.1f))), thin = 0.0004f + 0.0005f * large;
        for (int r = 0; r < Trail; r++)
        {
            float t = r / (Trail - 1f), wide = Mathf.Min(length * 0.3f, thin) * (r == Trail - 1 ? 0.35f : r == Trail - 2 ? 1.5f : Mathf.Lerp(1.5f, 0.75f, t * 1.5f));
            Vector3 middle = at + new Vector3(size * 0.25f * side + 0.0011f * Mathf.Sin(t * length * 170f + i), -size * 0.4f - length * t, 0.00003f);
            point[k++] = middle + Vector3.right * wide;
            point[k++] = middle + Vector3.left * wide;
        }
    }
}
