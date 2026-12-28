using UnityEngine;

// The tongue of a room: comes out of a doorway, feels its way over the floor and lifts its tip before your feet. One mesh, bent again every frame.
public class ThroatTongue
{
    public const int Rows = 60, Sides = 20;
    const float Wide = 0.78f, Thick = 0.24f;

    readonly Mesh mesh;
    readonly Vector3[] points = new Vector3[Rows * (Sides + 1)], normals = new Vector3[Rows * (Sides + 1)];
    Vector3 root, over, wanted, into;
    float floor, last;
    bool isPlaced;

    // Of what was made only the corners count, in rows from root to tip, and their colours.
    public ThroatTongue(Mesh made)
    {
        mesh = Object.Instantiate(made);
        mesh.MarkDynamic();
    }

    public void Free() => TripRoom.Discard(mesh);

    // Around what stands in the way, when there is a way around.
    public void Place(Transform mouth, Vector3 eye, float ground)
    {
        (floor, into) = (ground, -mouth.forward);
        root = mouth.position - into * 0.25f;
        Vector3 to = new Vector3(eye.x, floor, eye.z), side = Vector3.Cross(Vector3.up, into);
        float best = float.MaxValue;
        foreach (float aside in new[] { 0f, 1.6f, -1.6f, 3.2f, -3.2f, 4.8f, -4.8f })
        {
            Vector3 way = Vector3.Lerp(root, to, 0.5f) + side * aside;
            float worse = Mathf.Abs(aside);
            for (int i = 2; i < 10; i++) if (Physics.CheckSphere(Bent(root + into, way, to, i / 11f) + Vector3.up * 0.8f, 0.7f, ~0, QueryTriggerInteraction.Ignore)) worse += 10f;
            if (worse < best) (best, over) = (worse, way);
        }
    }

    static Vector3 Bent(Vector3 a, Vector3 b, Vector3 c, float t) => Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);

    static float Soft(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, v));

    public Mesh Shape(Vector3 eye, float reach, float seconds)
    {
        Vector3 ahead = Vector3.ProjectOnPlane(root - eye, Vector3.up), to = eye + Vector3.ClampMagnitude(ahead, 1.9f);
        to.y = floor;
        wanted = isPlaced ? Vector3.Lerp(wanted, to, 1f - Mathf.Exp(-2.5f * Mathf.Clamp(seconds - last, 0f, 0.1f))) : to;
        (isPlaced, last) = (true, seconds);

        const int row = Sides + 1;
        // Round over its last piece, however long it is, and most rows lie there.
        float blunt = 1f - Mathf.Min(0.5f, 0.6f / (Vector3.Distance(root, over) + Vector3.Distance(over, wanted)) / reach);
        for (int r = 0; r < Rows; r++)
        {
            float t = 1f - Mathf.Pow(1f - r / (Rows - 1f), 1.7f), on = t * reach;
            Vector3 middle = Bent(root, over, wanted, on), along = Bent(root, over, wanted, on + 0.01f) - middle;
            along.y = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, along.normalized);
            float tip = Soft(0.68f, 1f, t), round = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.InverseLerp(blunt, 1f, t), 2f)));
            float wide = Wide * Mathf.Lerp(1.15f, 0.62f, Soft(0f, 0.95f, t)) * Mathf.Max(round, 0.02f), thick = Thick * Mathf.Lerp(1.3f, 0.95f, t) * Mathf.Max(round, 0.05f);
            float swell = 0.07f * Mathf.Max(0f, Mathf.Sin(t * 16f - seconds * 5f)) * (1f - tip);
            middle += side * (0.16f * Mathf.Sin(t * 7f - seconds * 2.1f) * Soft(0f, 0.4f, t) + 0.3f * tip * Mathf.Sin(seconds * 2.6f));
            float lift = tip * (0.42f + 0.2f * Mathf.Sin(seconds * 3.7f)) - 0.16f * Mathf.Pow(Mathf.InverseLerp(blunt, 1f, t), 2f);
            for (int s = 0; s < row; s++)
            {
                float angle = 2f * Mathf.PI * s / Sides, x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                float groove = y > 0f ? 0.03f * Mathf.Exp(-x * x * 40f) * (1f - tip * 0.6f) : 0f, curl = x * x * (0.05f + 0.07f * tip) * round;
                points[r * row + s] = middle + side * (x * wide) + Vector3.up * (0.02f + thick * (y * 0.5f + 0.5f) + (y > 0f ? swell : 0f) - groove + curl + lift);
            }
        }
        for (int r = 0; r < Rows; r++)
            for (int s = 0; s < row; s++)
            {
                int before = s == 0 ? Sides - 1 : s - 1, after = s == Sides ? 1 : s + 1;
                Vector3 across = points[r * row + after] - points[r * row + before], down = points[Mathf.Min(r + 1, Rows - 1) * row + s] - points[Mathf.Max(r - 1, 0) * row + s];
                normals[r * row + s] = Vector3.Cross(across, down).normalized;
            }
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        return mesh;
    }
}
