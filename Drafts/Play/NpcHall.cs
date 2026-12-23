using System;
using System.Collections.Generic;
using UnityEngine;

// The floors of the great hall. It never moves and has stairs and a gallery, so it keeps its own points; the rest is felt with short rays.
public class NpcHall : NpcGround
{
    const float Upstairs = 5.4f, Shoulders = 0.24f;

    // The way where you cannot see where you are going: around the stairs, up them, and along the gallery.
    static readonly Vector3[] Points =
    {
        new Vector3(0f, 0f, 12.2f), new Vector3(0f, Upstairs, 22.5f),
        new Vector3(-6.9f, 0f, 11f), new Vector3(6.9f, 0f, 11f), new Vector3(-6.3f, 0f, 21f), new Vector3(6.3f, 0f, 21f), new Vector3(0f, 0f, 22.5f),
        new Vector3(-6f, Upstairs, 24.6f), new Vector3(6f, Upstairs, 24.6f), new Vector3(-9.6f, Upstairs, 22.5f), new Vector3(9.6f, Upstairs, 22.5f),
        new Vector3(-11.7f, Upstairs, 18.2f), new Vector3(11.7f, Upstairs, 18.2f), new Vector3(-11.7f, Upstairs, 2f), new Vector3(11.7f, Upstairs, 2f),
    };
    const int Foot = 0, Top = 1;
    static readonly (int, int)[] Ways = { (0, 1), (0, 2), (0, 3), (2, 3), (2, 4), (3, 5), (4, 6), (5, 6), (1, 7), (1, 8), (7, 9), (8, 10), (9, 11), (10, 12), (11, 13), (12, 14) };
    static readonly float[,] Lengths = Measure();
    static readonly RaycastHit[] hits = new RaycastHit[16];
    static readonly Collider[] close = new Collider[16];

    public NpcHall(string name, Vector3[] ports, Vector3[] portsOut) => (Name, Ports, PortsOut) = (name, ports, portsOut);

    static float[,] Measure()
    {
        int count = Points.Length;
        var far = new float[count, count];
        for (int i = 0; i < count; i++) for (int j = 0; j < count; j++) far[i, j] = i == j ? 0f : 1e6f;
        foreach ((int a, int b) in Ways) far[a, b] = far[b, a] = Vector3.Distance(Points[a], Points[b]);
        for (int k = 0; k < count; k++) for (int i = 0; i < count; i++) for (int j = 0; j < count; j++) far[i, j] = Mathf.Min(far[i, j], far[i, k] + far[k, j]);
        return far;
    }

    // Inside the walls with room for shoulders, or in the way through one of the doors.
    bool IsInside(Vector3 p)
    {
        if (p.z > 0.6f && p.z < 26.5f && Mathf.Abs(p.x) < 12.5f && 8f * Mathf.Abs(p.x) + 5f * p.z < 194f) return true;
        for (int i = 0; i < Ports.Length; i++)
        {
            Vector3 to = p - Ports[i], ahead = PortsOut[i];
            float along = Vector3.Dot(to, ahead);
            if (along > -1.8f && along <= 0f && Mathf.Abs(to.x * ahead.z - to.z * ahead.x) < 0.7f && Mathf.Abs(to.y) < 1f) return true;
        }
        return false;
    }

    static bool IsOnStairs(Vector3 p) => p.y > 0.3f && p.y < Upstairs - 0.2f;

    public override bool Has(Vector3 place) => IsInside(place) && place.y > -0.5f && place.y < Upstairs + 1f;

    // People are no floor and no wall; they are avoided in another way.
    public override bool Stands(Vector3 place, float clear, out Vector3 floor)
    {
        floor = place;
        if (!Has(place)) return false;
        float highest = float.NegativeInfinity;
        Vector3 normal = Vector3.up;
        int count = Physics.RaycastNonAlloc(place + Vector3.up * 0.8f, Vector3.down, hits, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (hits[i].point.y > highest && !(hits[i].collider is CharacterController)) (highest, normal) = (hits[i].point.y, hits[i].normal);
        if (highest == float.NegativeInfinity || normal.y < 0.7f) return false;
        // Not on top of a chair: only on the floor, upstairs, or on the slope of the stairs.
        if (normal.y > 0.97f && Mathf.Abs(highest) > 0.1f && Mathf.Abs(highest - Upstairs) > 0.1f) return false;
        floor.y = highest;
        count = Physics.OverlapSphereNonAlloc(floor + Vector3.up * 0.85f, Mathf.Min(clear, 0.4f), close, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (!(close[i] is CharacterController)) return false;
        return true;
    }

    // Only on the stairs they go one behind the other.
    public override float Room(Vector3 place) => IsOnStairs(place) ? 1.2f : 4f;

    // Walks from a to b in one line?
    public override bool Sees(Vector3 a, Vector3 b)
    {
        if (IsOnStairs(a) != IsOnStairs(b) || !IsOnStairs(a) && Mathf.Abs(a.y - b.y) > 0.6f) return false;
        Vector3 way = b - a;
        int count = Physics.SphereCastNonAlloc(a + Vector3.up * 0.65f, Shoulders, way.normalized, hits, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (hits[i].normal.y < 0.6f && !(hits[i].collider is CharacterController)) return false;
        return true;
    }

    bool SeesPoint(Vector3 from, int i) => IsOnStairs(from) ? i == Foot || i == Top : Sees(from, Points[i]);

    public override bool Route(Vector3 a, Vector3 b, List<Vector3> way)
    {
        // Close by they find the way around a chair by themselves.
        if (Sees(a, b) || IsOnStairs(a) == IsOnStairs(b) && Mathf.Abs(a.y - b.y) < 0.6f && Flat(b - a).magnitude < 4.5f)
        {
            way.Add(b);
            return true;
        }
        var fromA = new List<int>();
        var fromB = new List<int>();
        for (int i = 0; i < Points.Length; i++)
        {
            if (SeesPoint(a, i)) fromA.Add(i);
            if (SeesPoint(b, i)) fromB.Add(i);
        }
        float shortest = float.MaxValue;
        (int first, int last) = (-1, -1);
        foreach (int i in fromA)
            foreach (int j in fromB)
            {
                float length = Vector3.Distance(a, Points[i]) + Lengths[i, j] + Vector3.Distance(Points[j], b);
                if (length < shortest) (shortest, first, last) = (length, i, j);
            }
        if (first < 0) return false;
        for (int i = first; i != last; i = After(i, last)) way.Add(Points[i]);
        way.Add(Points[last]);
        way.Add(b);
        return true;
    }

    static int After(int a, int b)
    {
        foreach ((int i, int j) in Ways)
        {
            int other = i == a ? j : j == a ? i : -1;
            if (other >= 0 && Mathf.Abs(Vector3.Distance(Points[a], Points[other]) + Lengths[other, b] - Lengths[a, b]) < 0.01f) return other;
        }
        throw new InvalidOperationException($"No way from point {a} to {b} in the hall.");
    }
}
