using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The four friends once more, each in one mesh: tiny and running, stiff as a doll, and only the head.
public static class TripMeshes
{
    public const string Path = "Assets/Resources/Trip/Things.asset";
    const int HeadMost = 1500;
    // Every limb has its own share, so that no arm pays for a nose. Together 1,500 triangles.
    static readonly (string joint, int most)[] DollShares = { ("Eye L", 45), ("Eye R", 45), ("Head", 530), ("Body", 330), ("Upper arm L", 130), ("Upper arm R", 130), ("Upper leg L", 145), ("Upper leg R", 145) };

    // By number of the Speaker.
    public static readonly string[] Friends = { "2 The big one", "1 The IT nerd", "3 The tiny tourist", "4 The gym bro" };

    [MenuItem("Hotel/Models/Trip things")]
    public static string Build()
    {
        Directory.CreateDirectory("Assets/Resources/Trip");
        AssetDatabase.Refresh();
        AssetDatabase.DeleteAsset(Path);
        var things = ScriptableObject.CreateInstance<TripThings>();
        things.Clay = Model.Clay();
        things.Tiny = Array.ConvertAll(Friends, name => OfFriend(name, Run, person => Grounded(Carved(person, "Tiny " + name))));
        things.Dolls = Array.ConvertAll(Friends, name => OfFriend(name, Stiff, person => Grounded(Portioned(person, person, "Doll " + name, DollShares))));
        things.Heads = Array.ConvertAll(Friends, name => OfFriend(name, Stiff, person => Head(person, "Head " + name)));
        AssetDatabase.CreateAsset(things, Path);
        foreach (Mesh mesh in things.Tiny.Concat(things.Dolls).Concat(things.Heads)) AssetDatabase.AddObjectToAsset(mesh, things);
        AssetDatabase.SaveAssets();
        return string.Join("\n", things.Tiny.Concat(things.Dolls).Concat(things.Heads).Select(m => $"{m.name}: {m.GetIndexCount(0) / 3} triangles, {m.blendShapeCount} shapes, {m.bounds.min:F2} to {m.bounds.max:F2}"));
    }

    public static T OfFriend<T>(string name, Action<Transform> pose, Func<Transform, T> make)
    {
        var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab"));
        try
        {
            person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            pose(person.transform);
            return make(person.transform);
        }
        finally { Object.DestroyImmediate(person); }
    }

    public static Transform Named(Transform person, string name) => person.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    // ---- How they stand

    static void Turn(Transform person, string joint, float x, float y, float z) => Named(person, joint).localRotation = Quaternion.Euler(x, y, z);

    // Arms a little away from the body, as a doll comes out of its box.
    public static void Stiff(Transform person)
    {
        foreach (float side in new[] { -1f, 1f })
        {
            string which = side < 0f ? " L" : " R";
            Turn(person, "Upper arm" + which, 0f, 0f, side * 24f);
            Turn(person, "Lower arm" + which, -14f, 0f, side * -8f);
            Turn(person, "Upper leg" + which, 0f, 0f, side * 3f);
            Turn(person, "Lower leg" + which, 0f, 0f, side * -3f);
            Turn(person, "Foot" + which, 0f, side * 8f, 0f);
        }
        Turn(person, "Body", 0f, 0f, 0f);
        Turn(person, "Head", 0f, 0f, 0f);
    }

    // One leg far ahead, and the right arm straight up at whatever is above.
    static void Run(Transform person)
    {
        Turn(person, "Body", 14f, 0f, 0f);
        Turn(person, "Head", -30f, 10f, 0f);
        Turn(person, "Upper leg L", -62f, 0f, -3f);
        Turn(person, "Lower leg L", 58f, 0f, 0f);
        Turn(person, "Upper leg R", 24f, 0f, 3f);
        Turn(person, "Lower leg R", 62f, 0f, 0f);
        Turn(person, "Upper arm L", 48f, 0f, -14f);
        Turn(person, "Lower arm L", -82f, 0f, 0f);
        Turn(person, "Upper arm R", -186f, 0f, 14f);
        Turn(person, "Lower arm R", -8f, 0f, 0f);
    }

    // ---- What becomes of them

    static bool IsBelow(Transform part, Transform top) => part == top || part.IsChildOf(top);

    // Everything of a person that passes, seen from a joint. Open: how far the blend shapes "Open" of the face go.
    static MeshPile Gather(Transform person, Transform from, Func<Transform, bool> isWanted, int lod, float open = 0f)
    {
        var pile = new MeshPile();
        Matrix4x4 back = Matrix4x4.TRS(from.position, from.rotation, Vector3.one).inverse;
        foreach (MeshRenderer part in person.GetComponentsInChildren<MeshRenderer>().Where(r => isWanted(r.transform)))
        {
            Mesh mesh = Object.Instantiate(part.GetComponent<MeshFilter>().sharedMesh);
            int shape = mesh.GetBlendShapeIndex("Open");
            if (shape >= 0 && open > 0f)
            {
                var moved = new Vector3[mesh.vertexCount];
                mesh.GetBlendShapeFrameVertices(shape, 0, moved, null, null);
                mesh.SetVertices(mesh.vertices.Zip(moved, (a, b) => a + b * open).ToArray());
            }
            pile.Add(mesh, lod, back * part.transform.localToWorldMatrix);
            Object.DestroyImmediate(mesh);
        }
        return pile;
    }

    // Seen from a joint. A part belongs to the first joint above it that has a share; without one it is left out.
    static Mesh Portioned(Transform person, Transform from, string name, (string joint, int most)[] shares)
    {
        string Owner(Transform part)
        {
            Transform t = part;
            while (t != person && shares.All(s => s.joint != t.name)) t = t.parent;
            return t.name;
        }
        var pile = new MeshPile();
        foreach ((string joint, int most) in shares) pile.Add(DollMesh.Slimmed(Gather(person, from, t => Owner(t) == joint, 1).Raw(joint), most, 0.004f, 0.02f), 0, Matrix4x4.identity);
        return pile.ToMesh(name);
    }

    // How many sides and rings of a joint are left when it is cut out of one piece of wood. Together 292 triangles.
    static readonly (string joint, int sides, int rings)[] Blocks = { ("Head", 8, 4), ("Body", 8, 4), ("Upper arm L", 5, 2), ("Upper arm R", 5, 2), ("Lower arm L", 5, 3), ("Lower arm R", 5, 3), ("Upper leg L", 5, 2), ("Upper leg R", 5, 2), ("Lower leg L", 5, 2), ("Lower leg R", 5, 2), ("Foot L", 4, 2), ("Foot R", 4, 2) };

    // So small that only the outline and the colours count. Fewer triangles of the real mesh would be splinters.
    static Mesh Carved(Transform person, string name)
    {
        string Owner(Transform part)
        {
            Transform t = part;
            while (Blocks.All(b => b.joint != t.name)) t = t.parent;
            return t.name;
        }
        var s = new Sculpt();
        foreach ((string joint, int sides, int rings) in Blocks)
        {
            Transform from = Named(person, joint);
            Mesh real = Gather(person, from, t => Owner(t) == joint, 1).Raw(joint);
            float low = real.bounds.min.y, step = real.bounds.size.y / (rings - 1);
            // Corners everywhere, so that every ring finds some.
            real = DollMesh.Fine(real, step * 0.4f);
            Vector3[] points = real.vertices;
            Color[] colors = real.colors;
            var corners = new Vector3[rings, sides];
            for (int r = 0; r < rings; r++)
            {
                float y = low + r * step;
                Vector3[] near = points.Where(p => Mathf.Abs(p.y - y) <= step * 0.5f).ToArray();
                Vector3 middle = new Vector3((near.Min(p => p.x) + near.Max(p => p.x)) / 2f, y, (near.Min(p => p.z) + near.Max(p => p.z)) / 2f);
                for (int i = 0; i < sides; i++)
                {
                    float angle = (i + 0.5f) * 2f * Mathf.PI / sides;
                    var way = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                    // The ends are rounder.
                    corners[r, i] = middle + way * (near.Max(p => Vector3.Dot(p - middle, way)) * (r == 0 || r == rings - 1 ? 0.8f : 1f));
                }
            }
            void Side(params Vector3[] at)
            {
                Vector3 middle = at.Aggregate((a, b) => a + b) / at.Length, outward = (middle - real.bounds.center).normalized;
                Vector4 sum = Vector4.zero;
                // The shirt lies over the skin, so what is further out counts for more.
                for (int i = 0; i < points.Length; i++)
                {
                    float beyond = Vector3.Dot(points[i] - middle, outward);
                    sum += new Vector4(colors[i].r, colors[i].g, colors[i].b, 1f) * Mathf.Exp(100f * beyond - (points[i] - middle - outward * beyond).sqrMagnitude / (0.09f * step * step));
                }
                var paint = Paint.Of("#" + ColorUtility.ToHtmlStringRGB(new Color(sum.x / sum.w, sum.y / sum.w, sum.z / sum.w).gamma), 0.1f);
                Stonework.Flat(s, paint, person.InverseTransformDirection(from.TransformDirection(outward)), Array.ConvertAll(at, p => from.position + from.rotation * p));
            }
            for (int r = 0; r < rings - 1; r++)
                for (int i = 0; i < sides; i++) Side(corners[r, i], corners[r, (i + 1) % sides], corners[r + 1, (i + 1) % sides], corners[r + 1, i]);
            Side(Enumerable.Range(0, sides).Select(i => corners[0, i]).ToArray());
            Side(Enumerable.Range(0, sides).Select(i => corners[rings - 1, i]).ToArray());
        }
        return s.ToMesh(name);
    }

    // Feet on the floor.
    static Mesh Grounded(Mesh mesh)
    {
        float low = mesh.bounds.min.y;
        mesh.SetVertices(Array.ConvertAll(mesh.vertices, p => p - Vector3.up * low));
        mesh.RecalculateBounds();
        return mesh;
    }

    // A doll of which the head can turn, in so many times 450 and 410 triangles. Gives where the head goes.
    public static (Mesh body, Mesh head, Vector3 neck) Apart(Transform person, string name, int fine, Func<Color, Color> faded)
    {
        Transform joint = Named(person, "Head");
        Mesh body = Portioned(person, person, name + " body", new[] { ("Head", 0), ("Body", 150 * fine), ("Upper arm L", 75 * fine), ("Upper arm R", 75 * fine), ("Upper leg L", 75 * fine), ("Upper leg R", 75 * fine) }.Where(s => s.Item2 > 0).ToArray());
        Mesh head = Portioned(joint, joint, name + " head", new[] { ("Eye L", 40 * fine), ("Eye R", 40 * fine), ("Head", 330 * fine) });
        float low = body.bounds.min.y;
        foreach (Mesh mesh in new[] { body, head }) mesh.SetColors(Array.ConvertAll(mesh.colors, c => faded(c)));
        return (Grounded(body), head, person.InverseTransformPoint(joint.position) - Vector3.up * low);
    }

    static Mesh Head(Transform person, string name)
    {
        Transform joint = Named(person, "Head");
        Mesh Shape(float open) => Gather(person, joint, t => IsBelow(t, joint), 0, open).Raw(name);
        Mesh wide = Shape(1f), shut = Shape(0f);
        // The triangles of a mouth only exist while it is open.
        Vector3[][] shapes = { shut.vertices };
        Mesh head = DollMesh.Slimmed(wide, HeadMost, 0.004f, 0.02f, shapes);
        Vector3[] open = head.vertices, rest = shapes[0], melted = new Vector3[open.Length], none = new Vector3[open.Length];
        float size = joint.lossyScale.x;
        for (int i = 0; i < open.Length; i++) melted[i] = Melt(Vector3.Lerp(rest[i], open[i], 0.8f) / size) * size;
        head.SetVertices(rest);
        head.AddBlendShapeFrame("Open", 100f, open.Zip(rest, (a, b) => a - b).ToArray(), none, none);
        head.AddBlendShapeFrame("Melt", 100f, melted.Zip(rest, (a, b) => a - b).ToArray(), none, none);
        head.RecalculateBounds();
        return head;
    }

    // Eyes sink over the cheeks, the mouth becomes a long hole and the chin hangs on the chest. Like wax: lower goes further, and never evenly.
    static Vector3 Melt(Vector3 p)
    {
        float front = Mathf.SmoothStep(0f, 1f, (p.z + 0.02f) / 0.09f), below = Mathf.Clamp01((0.215f - p.y) / 0.2f), neck = Mathf.SmoothStep(0f, 1f, (p.y + 0.04f) / 0.06f);
        float strand = 0.75f + 0.35f * Mathf.Sin(p.x * 62f + 0.6f) * Mathf.Sin(p.x * 27f + 1.9f), lip = Mathf.SmoothStep(0f, 1f, (0.092f - p.y) / 0.02f) * Mathf.Exp(-p.x * p.x / 0.0034f);
        float eye = Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x) - 0.046f) / 0.034f, 2f) - Mathf.Pow((p.y - 0.18f) / 0.036f, 2f));
        float down = front * neck * (0.022f * strand + 0.15f * below * below * strand + 0.1f * lip) + front * 0.055f * eye;
        // What hangs gets thinner, and lies against the chest.
        float hangs = Mathf.Clamp01(down / 0.2f);
        return new Vector3(p.x * (1f - 0.28f * hangs) + 0.012f * eye * Mathf.Sign(p.x), p.y - down, p.z + 0.02f * hangs - 0.01f * eye);
    }
}
