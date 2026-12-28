using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

// The room somebody is in, lent to a trip: what is large and flat gets so many corners that it can bend. After Restore everything is as it was.
public class TripRoom
{
    // Longest side of a triangle, and how large something must be before it counts. In metres.
    const float Longest = 0.42f, Large = 2.2f;

    class Part
    {
        public MeshFilter Filter;
        public Mesh Before, Now;
        public Task Work;
        public bool IsFine;
        public List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
        public List<Color> Colors = new List<Color>();
        public List<Vector4> Surfaces = new List<Vector4>(), Seconds = new List<Vector4>();
        public List<int> Corners = new List<int>();
    }

    public readonly Room Room;
    // As House marks it: everything in this room is drawn with this number.
    public readonly uint Number;
    readonly List<Part> parts = new List<Part>();
    int handed, next;

    // Without a House somebody is taking pictures of one room.
    public static Room Here => House.Now != null ? House.Now.Rooms[House.Now.Here] : Object.FindAnyObjectByType<Room>();

    public TripRoom(Room room)
    {
        Room = room;
        foreach (MeshRenderer drawn in room.GetComponentsInChildren<MeshRenderer>())
        {
            if (Number == 0) Number = drawn.GetShaderUserValue();
            if (drawn.shadowCastingMode == ShadowCastingMode.ShadowsOnly || drawn.GetComponentInParent<Door>() != null) continue;
            var filter = drawn.GetComponent<MeshFilter>();
            Vector3 size = drawn.localBounds.size;
            if (filter.sharedMesh != null && Mathf.Max(size.x, Mathf.Max(size.y, size.z)) > Large) parts.Add(new Part { Filter = filter, Before = filter.sharedMesh });
        }
    }

    // Large triangles that are bent at their corners only would tear loose from their neighbours.
    public bool IsReady => next == parts.Count;

    // Every frame: hands one mesh to another core, and hangs one up that is ready.
    public void Update()
    {
        if (handed < parts.Count) Hand(parts[handed++]);
        if (next < handed && parts[next].Work.IsCompleted) Finish(parts[next++]);
    }

    static void Hand(Part part)
    {
        part.Before.GetTriangles(part.Corners, 0, 0, true);
        part.Before.GetVertices(part.Points);
        part.Before.GetNormals(part.Normals);
        part.Before.GetColors(part.Colors);
        part.Before.GetUVs(0, part.Surfaces);
        part.Before.GetUVs(2, part.Seconds);
        part.Work = Task.Run(() =>
        {
            part.IsFine = !IsCoarse(part);
            if (!part.IsFine) Split(part);
        });
    }

    static void Finish(Part part)
    {
        part.Work.GetAwaiter().GetResult();
        if (part.IsFine) return;
        part.Now = new Mesh { name = part.Before.name + " that bends", indexFormat = part.Points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        part.Now.SetVertices(part.Points);
        part.Now.SetNormals(part.Normals);
        part.Now.SetColors(part.Colors);
        part.Now.SetUVs(0, part.Surfaces);
        part.Now.SetUVs(2, part.Seconds);
        part.Now.SetTriangles(part.Corners, 0, false);
        part.Now.bounds = part.Before.bounds;
        part.Now.UploadMeshData(true);
        part.Filter.sharedMesh = part.Now;
    }

    public void Restore()
    {
        foreach (Part part in parts)
        {
            if (part.Now == null) continue;
            if (part.Filter != null) part.Filter.sharedMesh = part.Before;
            Discard(part.Now);
        }
        parts.Clear();
    }

    // Pictures are taken without Play Mode.
    public static void Discard(Object made)
    {
        if (Application.isPlaying) Object.Destroy(made);
        else Object.DestroyImmediate(made);
    }

    static float Side(Part part, int a, int b) => (part.Points[a] - part.Points[b]).sqrMagnitude;

    static bool IsCoarse(Part part)
    {
        const float most = 4f * Longest * Longest;
        for (int t = 0; t < part.Corners.Count; t += 3) if (Side(part, part.Corners[t], part.Corners[t + 1]) > most || Side(part, part.Corners[t + 1], part.Corners[t + 2]) > most) return true;
        return false;
    }

    // Always the longest side in two, and only its length decides: the triangle on its other side does the same, so no slit opens.
    static void Split(Part part)
    {
        var halves = new Dictionary<long, int>();
        var open = new Stack<(int, int, int)>();
        var done = new List<int>(part.Corners.Count * 3);
        for (int t = 0; t < part.Corners.Count; t += 3) open.Push((part.Corners[t], part.Corners[t + 1], part.Corners[t + 2]));
        while (open.Count > 0)
        {
            (int a, int b, int c) = open.Pop();
            float ab = Side(part, a, b), bc = Side(part, b, c), ca = Side(part, c, a), most = Mathf.Max(ab, Mathf.Max(bc, ca));
            if (most <= Longest * Longest)
            {
                done.Add(a);
                done.Add(b);
                done.Add(c);
                continue;
            }
            if (most == bc) (a, b, c) = (b, c, a);
            else if (most == ca) (a, b, c) = (c, a, b);
            int half = Half(part, halves, a, b);
            open.Push((a, half, c));
            open.Push((half, b, c));
        }
        part.Corners = done;
    }

    static int Half(Part part, Dictionary<long, int> halves, int a, int b)
    {
        long key = (long)Mathf.Min(a, b) << 32 | (uint)Mathf.Max(a, b);
        if (halves.TryGetValue(key, out int half)) return half;
        halves[key] = half = part.Points.Count;
        part.Points.Add((part.Points[a] + part.Points[b]) / 2f);
        part.Normals.Add((part.Normals[a] + part.Normals[b]).normalized);
        part.Colors.Add((part.Colors[a] + part.Colors[b]) / 2f);
        part.Surfaces.Add((part.Surfaces[a] + part.Surfaces[b]) / 2f);
        part.Seconds.Add((part.Seconds[a] + part.Seconds[b]) / 2f);
        return half;
    }
}
