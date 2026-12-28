using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Where a room could have faces: on the back of every chair, in every portrait, on candles and jars, on the handles of its doors. Works for any room, because it only looks at the shape of what stands there.
public static class FacePlaces
{
    public const int Most = 40;
    // So many times a real head is the one that fills a doorway.
    public const float Large = 5f;
    // Of a real head, chin to crown. In metres.
    const float Head = 0.27f, Handle = 1.08f, Leaf = -0.72f;
    // In metres: nobody appears closer than Close or further than Far, and two never touch.
    const float Close = 1.7f, Far = 11f, Apart = 0.42f;

    public struct Place
    {
        // The middle of the face, and how many times a real head it is.
        public Vector3 At;
        public Quaternion Turn;
        public float Size;
        // From 0 to 1, the nearest first.
        public float Later;
    }

    public static Place[] In(Room room, Transform view, uint seed)
    {
        var all = new List<(Place place, float worth)>();
        void Add(Vector3 at, Vector3 looks, float high, float better)
        {
            float far = Vector3.Distance(at, view.position);
            if (far < Close || far > Far) return;
            bool isAhead = Vector3.Dot((at - view.position).normalized, view.forward) > 0.4f;
            all.Add((new Place { At = at, Turn = Quaternion.LookRotation(looks), Size = high / Head, Later = Mathf.InverseLerp(Close, Far, far) }, better + (isAhead ? 3f : 0f) - far * 0.45f));
        }

        foreach (Room.Port port in room.Ports)
            foreach (float side in new[] { -0.17f, 0.17f }) Add(port.At.TransformPoint(side, Handle, Leaf), -port.At.forward, 0.2f, 6f);

        // The doorway you look towards is one great face.
        Transform across = null;
        foreach (Room.Port port in room.Ports)
        {
            Vector3 way = port.At.position - view.position;
            if (way.magnitude > 5f && Vector3.Dot(way.normalized, view.forward) > 0.5f && (across == null || way.magnitude < Vector3.Distance(across.position, view.position))) across = port.At;
        }

        var tops = new Dictionary<Mesh, Vector3>();
        foreach (Transform thing in room.Things)
        {
            MeshRenderer large = null;
            foreach (MeshRenderer part in thing.GetComponentsInChildren<MeshRenderer>())
            {
                if (part.shadowCastingMode == ShadowCastingMode.ShadowsOnly || !part.enabled) continue;
                if (part.name.StartsWith("Candle") && part.localBounds.size.y < 0.5f) Add(part.bounds.center, view.position - part.bounds.center, 0.15f, 4f);
                if (large == null || part.localBounds.size.sqrMagnitude > large.localBounds.size.sqrMagnitude) large = part;
            }
            if (large == null) continue;
            Vector3 size = large.localBounds.size;
            float most = Mathf.Max(size.x, Mathf.Max(size.y, size.z)), least = Mathf.Min(size.x, Mathf.Min(size.y, size.z)), between = size.x + size.y + size.z - most - least;
            if (most < 0.16f || most > 3.2f) continue;
            if (least < 0.16f && between > 0.25f && size.y > least)
            {
                // Flat and upright: a picture. The face comes out of the canvas, on the side of the room.
                Transform at = large.transform;
                Vector3 out1 = size.x <= size.z ? at.right : at.forward, middle = at.TransformPoint(large.localBounds.center), inside = room.transform.TransformPoint(room.Bounds.center) - middle;
                if (Mathf.Abs(out1.y) > 0.6f) continue;
                if (Vector3.Dot(out1, Vector3.ProjectOnPlane(inside, Vector3.up)) < 0f) out1 = -out1;
                Add(middle + out1 * (least * 0.5f + 0.02f) + Vector3.up * size.y * 0.08f, out1, Mathf.Clamp(between * 0.72f, 0.2f, 0.75f), 5f);
                continue;
            }
            Mesh mesh = large.GetComponent<MeshFilter>().sharedMesh;
            if (!tops.TryGetValue(mesh, out Vector3 top)) tops[mesh] = top = Top(mesh);
            Vector3 place = large.transform.TransformPoint(top);
            if (place.y - room.transform.position.y > 3.6f) continue;
            float high = Mathf.Clamp(most * 0.27f, 0.14f, 0.34f);
            Add(place + Vector3.up * high * 0.28f, large.transform.forward, high, thing.name.Contains("chair") ? 5f : 2.5f);
        }

        all.Sort((a, b) => b.worth.CompareTo(a.worth));
        var chosen = new List<Place>();
        if (across != null) chosen.Add(new Place { At = across.TransformPoint(0f, 1.55f, Leaf), Turn = Quaternion.LookRotation(-across.forward), Size = 2.5f / Head, Later = 1f });
        foreach ((Place place, float _) in all)
        {
            if (chosen.Count == Most) break;
            if (!chosen.Exists(c => (c.At - place.At).sqrMagnitude < Apart * Apart)) chosen.Add(place);
        }
        return chosen.ToArray();
    }

    // The middle of its highest tenth: the rail of a chair, the lid of a jar.
    static Vector3 Top(Mesh mesh)
    {
        Bounds bounds = mesh.bounds;
        float from = bounds.max.y - bounds.size.y * 0.1f;
        Vector3 sum = Vector3.zero;
        int count = 0;
        foreach (Vector3 point in mesh.vertices)
        {
            if (point.y < from) continue;
            sum += point;
            count++;
        }
        return sum / count;
    }
}
