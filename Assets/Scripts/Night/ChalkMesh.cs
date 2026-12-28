using System.Collections.Generic;
using UnityEngine;

// What is drawn in chalk on one thing that moves as a whole: a room, or half a leaf of a door. In the places of that thing.
public class ChalkMesh
{
    // Half as wide, and what a dot is long. In metres.
    const float Half = 0.007f, Dot = 0.009f, Off = 0.002f;
    public const int Most = 3000;

    public class Stroke
    {
        public int Body;
        public readonly List<Vector3> At = new List<Vector3>(), Out = new List<Vector3>();
    }

    static readonly List<Vector3> places = new List<Vector3>(), normals = new List<Vector3>();
    static readonly List<Vector2> across = new List<Vector2>();
    static readonly List<int> triangles = new List<int>();

    public readonly List<Stroke> Strokes = new List<Stroke>();
    // Before it was hung somewhere there is nothing to see.
    public MeshFilter Look;
    public bool IsDirty;
    int count;

    public void Begin(int body) => Strokes.Add(new Stroke { Body = body });

    public Stroke Last(int body) => Strokes.FindLast(s => s.Body == body);

    public void Add(Stroke stroke, Vector3 at, Vector3 out_)
    {
        stroke.At.Add(at);
        stroke.Out.Add(out_);
        IsDirty = true;
        // The oldest goes, but never what somebody is drawing.
        for (count++; count > Most && Strokes[0] != stroke; Strokes.RemoveAt(0)) count -= Strokes[0].At.Count;
    }

    // From the floor. True when there was something.
    public bool Wipe(Vector3 middle, float wide)
    {
        bool hasWiped = false;
        for (int i = Strokes.Count - 1; i >= 0; i--)
        {
            Stroke old = Strokes[i];
            bool IsWiped(int k) => old.Out[k].y > 0.6f && Mathf.Abs(old.At[k].y - middle.y) < 0.35f && Vector3.ProjectOnPlane(old.At[k] - middle, Vector3.up).magnitude < wide;
            bool isHit = false;
            for (int k = 0; k < old.At.Count; k++) isHit |= IsWiped(k);
            if (!isHit) continue;
            hasWiped = IsDirty = true;
            Strokes.RemoveAt(i);
            Stroke now = null;
            int at = i;
            for (int k = 0; k < old.At.Count; k++)
            {
                if (IsWiped(k))
                {
                    now = null;
                    count--;
                    continue;
                }
                if (now == null) Strokes.Insert(at++, now = new Stroke { Body = old.Body });
                now.At.Add(old.At[k]);
                now.Out.Add(old.Out[k]);
            }
        }
        return hasWiped;
    }

    public void Show()
    {
        IsDirty = false;
        places.Clear();
        normals.Clear();
        across.Clear();
        triangles.Clear();
        foreach (Stroke stroke in Strokes)
        {
            int last = stroke.At.Count - 1;
            float along = 0f;
            for (int i = 0; i <= last; i++)
            {
                Vector3 out_ = stroke.Out[i], way = stroke.At[Mathf.Min(i + 1, last)] - stroke.At[Mathf.Max(i - 1, 0)];
                if (way.sqrMagnitude < 1e-8f) way = Vector3.Cross(out_, Mathf.Abs(out_.y) > 0.9f ? Vector3.right : Vector3.up);
                Vector3 side = Vector3.Cross(out_, way).normalized * Half;
                if (i > 0) along += (stroke.At[i] - stroke.At[i - 1]).magnitude;
                Pair(stroke.At[i] + out_ * Off, side, out_, along);
                if (last == 0) Pair(stroke.At[i] + out_ * Off + way.normalized * Dot, side, out_, Dot);
                if (i == 0 && last > 0) continue;
                int a = places.Count - 4;
                triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }
        }
        Mesh mesh = Look.sharedMesh;
        mesh.Clear();
        mesh.SetVertices(places);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, across);
        mesh.SetTriangles(triangles, 0);
    }

    static void Pair(Vector3 at, Vector3 side, Vector3 out_, float along)
    {
        places.Add(at - side);
        places.Add(at + side);
        normals.Add(out_);
        normals.Add(out_);
        across.Add(new Vector2(-1f, along));
        across.Add(new Vector2(1f, along));
    }
}
