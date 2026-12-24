using System;
using UnityEngine;

// The painted eyes of a room follow whoever plays here, but never while somebody looks straight at them.
public class Onlookers : MonoBehaviour
{
    const float Way = 0.012f, Pace = 0.03f, StraightAt = 12f;

    public Room Room;
    public Transform Viewer;
    public Transform[] Eyes;

    Vector3[] rests;

    void Awake() => rests = Array.ConvertAll(Eyes, e => e.localPosition);

    void Update()
    {
        if (!Room.IsShown) return;
        for (int i = 0; i < Eyes.Length; i++)
        {
            if (Vector3.Angle(Viewer.forward, Eyes[i].position - Viewer.position) < StraightAt) continue;
            Vector3 way = Eyes[i].parent.InverseTransformPoint(Viewer.position) - rests[i];
            Vector3 goes = rests[i] + (Vector3)Vector2.ClampMagnitude(new Vector2(way.x, way.y) / Mathf.Max(0.5f, Mathf.Abs(way.z)) * Way, Way);
            Eyes[i].localPosition = Vector3.MoveTowards(Eyes[i].localPosition, goes, Pace * Time.deltaTime);
        }
    }
}
