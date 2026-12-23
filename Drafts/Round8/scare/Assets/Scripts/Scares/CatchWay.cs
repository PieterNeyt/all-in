using System.Collections.Generic;
using UnityEngine;

// A line over the floor, by metres from its beginning.
public class CatchWay
{
    readonly List<Vector3> points;
    readonly List<float> far = new List<float> { 0f };

    public CatchWay(IEnumerable<Vector3> way)
    {
        points = new List<Vector3>(way);
        for (int i = 1; i < points.Count; i++) far.Add(far[i - 1] + Vector3.Distance(points[i - 1], points[i]));
    }

    public float Length => far[far.Count - 1];
    public Vector3 End => points[points.Count - 1];

    public void Add(Vector3 point)
    {
        far.Add(Length + Vector3.Distance(End, point));
        points.Add(point);
    }

    public Vector3 At(float gone)
    {
        int i = 1;
        while (i < points.Count - 1 && far[i] < gone) i++;
        return points.Count == 1 ? points[0] : Vector3.Lerp(points[i - 1], points[i], Mathf.InverseLerp(far[i - 1], far[i], gone));
    }

    // Where it goes from here, over half a metre so that a corner is not a jerk. Always level.
    public Vector3 Along(float gone)
    {
        Vector3 way = At(gone + 0.25f) - At(gone - 0.25f);
        way.y = 0f;
        return way.normalized;
    }
}
