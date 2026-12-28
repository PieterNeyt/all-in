using UnityEngine;

// While somebody pulls, something goes out of his chest and into the heart of the soul. Nobody told them about that.
public class SoulThreads
{
    const int Points = 18, PerBody = Points * 2;
    const float Half = 0.05f, ChestLow = 0.32f;

    public readonly MeshRenderer Look;
    readonly Mesh mesh = new Mesh { name = "Soul threads" };
    readonly Vector3[] places = new Vector3[Crew.Most * PerBody];
    readonly Vector4[] wheres = new Vector4[Crew.Most * PerBody];
    readonly float[] strong = new float[Crew.Most];

    public SoulThreads(Material veil, Transform on)
    {
        var thing = new GameObject("Soul threads", typeof(MeshFilter), typeof(MeshRenderer));
        thing.transform.SetParent(on, false);
        Look = thing.GetComponent<MeshRenderer>();
        Look.sharedMaterial = veil;
        mesh.MarkDynamic();
        var corners = new int[Crew.Most * (Points - 1) * 6];
        for (int body = 0, at = 0; body < Crew.Most; body++)
            for (int k = 0; k < Points - 1; k++, at += 6)
            {
                int a = body * PerBody + k * 2;
                (corners[at], corners[at + 1], corners[at + 2], corners[at + 3], corners[at + 4], corners[at + 5]) = (a, a + 1, a + 2, a + 2, a + 1, a + 3);
            }
        mesh.SetVertices(places);
        mesh.triangles = corners;
        thing.GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    public void Show(SoulCage cage, int hands, float pull, float time, Vector3 heart, Vector3 eye)
    {
        bool isSeen = false;
        for (int body = 0; body < Crew.Most; body++)
        {
            bool holds = (hands >> body & 1) != 0 && !cage.IsFree;
            strong[body] = Mathf.MoveTowards(strong[body], holds ? Mathf.Lerp(0.35f, 1f, pull) : 0f, Time.deltaTime * 1.5f);
            isSeen |= strong[body] > 0f;
            Player who = Crew.Now.Bodies[body];
            // A bit below and before the own eyes, so that he sees it leave.
            Vector3 chest = who.Eye.position + Vector3.down * ChestLow + who.transform.forward * 0.14f, middle = (chest + heart) / 2f + Vector3.down * 0.18f;
            Vector3 aside = Vector3.Cross(heart - chest, Vector3.up).normalized;
            for (int k = 0; k < Points; k++)
            {
                float t = k / (Points - 1f), swell = Mathf.Sin(t * Mathf.PI);
                Vector3 at = Vector3.Lerp(Vector3.Lerp(chest, middle, t), Vector3.Lerp(middle, heart, t), t) + (aside * Mathf.Sin(time * 2.3f - t * 9f + body) + Vector3.up * Mathf.Sin(time * 1.9f - t * 7f + body * 2f)) * (0.045f * swell);
                Vector3 wide = Vector3.Cross(heart - chest, eye - at).normalized * (Half * (0.5f + 0.7f * swell + 0.35f * Mathf.Sin(time * 6f - t * 14f)));
                int first = body * PerBody + k * 2;
                (places[first], places[first + 1]) = (at - wide, at + wide);
                // Along runs backwards in the shader, so what goes through it runs to the soul.
                float along = 0.06f + 0.4f * (1f - t);
                (wheres[first], wheres[first + 1]) = (new Vector4(-1f, along, strong[body], body * 0.61f), new Vector4(1f, along, strong[body], body * 0.61f));
            }
        }
        Look.enabled = isSeen;
        if (!isSeen) return;
        Look.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        mesh.SetVertices(places);
        mesh.SetUVs(0, wheres);
        mesh.RecalculateBounds();
    }
}
