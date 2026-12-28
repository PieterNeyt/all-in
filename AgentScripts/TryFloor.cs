using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Surfaces that lie in each other around the front door, where the camera sees them: they flicker.
// Start: the real START of the lobby, with a picture of every frame. trial.sh Menu TryFloor TryFloor.Start "[\"before\"]" 300. Pictures Temp/Shots/floor_before/
// Walk: the walk out of the castle, without playing and without saving the scene: script run --entry TryFloor.Walk.
public static class TryFloor
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    // Metres: closer than this is the same place. Only around the front door, in the space of the castle.
    const float Same = 0.001f, Cell = 0.5f, Least = 0.0004f;
    static readonly Bounds Around = new Bounds(new Vector3(0f, 6f, -14f), new Vector3(20f, 14f, 28f));

    class Face
    {
        public Vector3 A, B, C, Normal;
        public string Of;
        public bool IsTwoSided;
        // Colour and the two sets of numbers of the shader: two faces with the same paint do not flicker.
        public Vector4 Color, Surface, Second;
        public Material Look;
    }

    struct Eye
    {
        public Vector3 At;
        public Quaternion Turn;
        public float Wide;
    }

    public static async Task<string> Start(string name)
    {
        string folder = $"Temp/Shots/floor_{name}";
        Directory.CreateDirectory(folder);
        Application.runInBackground = true;
        string kept = PlayerPrefs.GetString("Night kept by name", ""), called = PlayerPrefs.GetString("Name", "");
        float loud = AudioListener.volume;
        AudioListener.volume = 0f;
        var report = new List<string>();
        try
        {
            PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Full HD");
            var menu = Object.FindAnyObjectByType<Menu>();
            menu.GetType().GetMethod("Meet", Hidden).Invoke(menu, null);
            Session session = Session.Open();
            session.GetType().GetMethod("Begin", Hidden).Invoke(session, null);
            session.Wire.SetConnectionData("127.0.0.1", 7834, "127.0.0.1");
            session.GetType().GetProperty("IsBusy", Hidden).SetValue(session, false);
            if (!session.Manager.StartHost()) throw new Exception("no host");
            while (NetPlayer.Mine == null) await Task.Yield();
            while (!menu.Stage.IsOpen) await Task.Yield();
            for (float t = Time.realtimeSinceStartup + 25f; Time.realtimeSinceStartup < t;) await Task.Yield();
            report.Add("shut: " + Measure(menu.Stage.Doors[0].parent, new List<Eye> { Now(menu.Eye) }));
            var eyes = new List<Eye>();
            Time.captureFramerate = 30;
            NetWorld.Now.StartRpc();
            for (int i = 0; i < 126; i++)
            {
                await Task.Yield();
                ScreenCapture.CaptureScreenshot($"{folder}/{i:000}.png");
                if (i % 12 == 0) eyes.Add(Now(menu.Eye));
            }
            report.Add("open: " + Measure(menu.Stage.Doors[0].parent, eyes));
            session.Leave();
        }
        finally
        {
            Time.captureFramerate = 0;
            AudioListener.volume = loud;
            PlayerPrefs.SetString("Name", called);
            if (kept == "") PlayerPrefs.DeleteKey("Night kept by name");
            else PlayerPrefs.SetString("Night kept by name", kept);
        }
        File.WriteAllLines($"Temp/Shots/floor_{name}.txt", report);
        return "\n" + string.Join("\n", report);
    }

    static Eye Now(Camera eye) => new Eye { At = eye.transform.position, Turn = eye.transform.rotation, Wide = eye.fieldOfView };

    // The great door and the hall stand in the castle of the morning, and the camera goes as in WalkOut.View, every half second.
    public static string Walk(string name)
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Night.unity");
        var root = (GameObject)PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>(WalkOut.Path));
        root.transform.position = new Vector3(4000f, 0f, 0f);
        Transform castle = root.GetComponentsInChildren<Transform>(true).First(t => t.name == "Castle film");
        foreach (string leaf in new[] { "Door L", "Door R" }) castle.GetComponentsInChildren<Transform>(true).First(t => t.name == leaf).gameObject.SetActive(false);
        Transform hall = Object.FindAnyObjectByType<House>().Rooms[NightRing.Hall].transform;
        hall.gameObject.SetActive(true);
        hall.SetPositionAndRotation(root.transform.TransformPoint(0f, 3.02f, -10.45f), Quaternion.identity);
        GreatDoor door = Object.FindAnyObjectByType<GreatDoor>();
        (door.LeafL.localRotation, door.LeafR.localRotation) = (Quaternion.Euler(0f, 88f, 0f), Quaternion.Euler(0f, -88f, 0f));
        foreach (Renderer part in door.PorchSolid.transform.parent.GetComponentsInChildren<Renderer>()) part.enabled = false;
        var eyes = new List<Eye>();
        void Add(Vector3 at, Vector3 looks, float wide) => eyes.Add(new Eye { At = root.transform.TransformPoint(at), Turn = Quaternion.LookRotation(looks - at), Wide = wide });
        for (float since = 0f; since < 14f; since += 0.5f)
        {
            if (since < 7.6f)
            {
                var at = new Vector3(0f, 4.62f, -3.1f - 1.5f * since);
                Add(at, at + new Vector3(0f, -0.03f, -1f), 62f);
            }
            else if (since < 11.4f)
            {
                float t = (since - 7.6f) / 3.8f, up = Mathf.SmoothStep(0f, 1f, t);
                Add(new Vector3(1.1f - 0.5f * t, 2.3f + 1.9f * up, -24.5f - 4f * t), new Vector3(0f, Mathf.Lerp(4.1f, 3.6f, up), -14f), 40f);
            }
            else
            {
                float t = 1f - Mathf.Exp(-(since - 11.4f) * 0.16f);
                Add(new Vector3(-1.9f + 0.7f * t, 4.1f + 0.7f * t, -16.4f + 0.6f * t), new Vector3(0.4f, 1.6f + 1.9f * t, -44f), 50f);
            }
        }
        string report = $"walk out, door at {root.transform.InverseTransformPoint(door.transform.position):0.00}: " + Measure(castle, eyes);
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText($"Temp/Shots/floor_walk_{name}.txt", report);
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        return "\n" + report;
    }

    // ---- The measuring

    static List<Face> Faces(Transform castle)
    {
        var all = new List<Face>();
        foreach (MeshRenderer look in Object.FindObjectsByType<MeshRenderer>())
        {
            if (!look.enabled || !look.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
            if (look.sharedMaterial != null && look.sharedMaterial.renderQueue >= 3000) continue;
            var box = new Bounds(castle.TransformPoint(Around.center), Around.size + Vector3.one * 8f);
            if (!box.Intersects(look.bounds)) continue;
            using Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
            using var points = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
            data[0].GetVertices(points);
            using var colors = new Unity.Collections.NativeArray<Color>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
            using var surfaces = new Unity.Collections.NativeArray<Vector4>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
            using var seconds = new Unity.Collections.NativeArray<Vector4>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
            if (data[0].HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)) data[0].GetColors(colors);
            if (data[0].HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) data[0].GetUVs(0, surfaces);
            if (data[0].HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2)) data[0].GetUVs(2, seconds);
            Matrix4x4 to = castle.worldToLocalMatrix * look.transform.localToWorldMatrix;
            string of = look.transform.parent == null ? look.name : $"{look.transform.parent.name}/{look.name}";
            bool isTwoSided = look.sharedMaterial != null && look.sharedMaterial.HasProperty("_Cull") && look.sharedMaterial.GetFloat("_Cull") == 0f;
            for (int part = 0; part < data[0].subMeshCount; part++)
            {
                using var corners = new Unity.Collections.NativeArray<int>(data[0].GetSubMesh(part).indexCount, Unity.Collections.Allocator.Temp);
                data[0].GetIndices(corners, part);
                for (int i = 0; i + 2 < corners.Length; i += 3)
                {
                    var face = new Face { A = to.MultiplyPoint3x4(points[corners[i]]), B = to.MultiplyPoint3x4(points[corners[i + 1]]), C = to.MultiplyPoint3x4(points[corners[i + 2]]), Of = of, IsTwoSided = isTwoSided, Color = colors[corners[i]], Surface = surfaces[corners[i]], Second = seconds[corners[i]], Look = look.sharedMaterial };
                    Vector3 across = Vector3.Cross(face.B - face.A, face.C - face.A);
                    if (across.magnitude < 1e-7f) continue;
                    face.Normal = across.normalized;
                    if (Box(face).Intersects(Around)) all.Add(face);
                }
            }
        }
        return all;
    }

    static Bounds Box(Face face)
    {
        var box = new Bounds(face.A, Vector3.zero);
        box.Encapsulate(face.B);
        box.Encapsulate(face.C);
        return box;
    }

    static string Measure(Transform castle, List<Eye> eyes)
    {
        List<Face> all = Faces(castle);
        var cells = new Dictionary<Vector3Int, List<int>>();
        for (int i = 0; i < all.Count; i++)
        {
            Bounds box = Box(all[i]);
            Vector3Int low = Vector3Int.FloorToInt((Vector3.Max(box.min, Around.min) - Vector3.one * Same) / Cell), high = Vector3Int.FloorToInt((Vector3.Min(box.max, Around.max) + Vector3.one * Same) / Cell);
            for (int x = low.x; x <= high.x; x++) for (int y = low.y; y <= high.y; y++) for (int z = low.z; z <= high.z; z++)
            {
                var at = new Vector3Int(x, y, z);
                if (!cells.TryGetValue(at, out List<int> here)) cells[at] = here = new List<int>();
                here.Add(i);
            }
        }
        Eye[] inside = eyes.Select(e => new Eye { At = castle.InverseTransformPoint(e.At), Turn = Quaternion.Inverse(castle.rotation) * e.Turn, Wide = e.Wide }).ToArray();
        var done = new HashSet<long>();
        var found = new Dictionary<string, (float all, float seen, Vector3 low, Vector3 high)>();
        foreach (List<int> here in cells.Values)
            for (int i = 0; i < here.Count; i++)
                for (int j = i + 1; j < here.Count; j++)
                {
                    Face a = all[here[i]], b = all[here[j]];
                    float with = Vector3.Dot(a.Normal, b.Normal);
                    if (Mathf.Abs(with) < 0.9998f || with < 0f && !(a.IsTwoSided && b.IsTwoSided) || Mathf.Abs(Vector3.Dot(a.Normal, b.A - a.A)) > 0.05f) continue;
                    if (a.Look == b.Look && Vector4.Distance(a.Color, b.Color) < 0.02f && Vector4.Distance(a.Surface, b.Surface) < 0.02f && Vector4.Distance(a.Second, b.Second) < 0.02f) continue;
                    if (!done.Add((long)Mathf.Min(here[i], here[j]) << 32 | (uint)Mathf.Max(here[i], here[j]))) continue;
                    List<Vector3> shared = Shared(a, b);
                    if (shared.Count < 3) continue;
                    Vector3 middle = shared.Aggregate(Vector3.zero, (sum, p) => sum + p) / shared.Count;
                    if (Mathf.Abs(Vector3.Dot(b.Normal, b.A - middle)) > Same) continue;
                    float area = 0f;
                    for (int k = 1; k + 1 < shared.Count; k++) area += Vector3.Cross(shared[k] - shared[0], shared[k + 1] - shared[0]).magnitude / 2f;
                    if (area < Least) continue;
                    bool isSeen = shared.Select(p => Vector3.Lerp(middle, p, 0.85f)).Append(middle).Any(p => inside.Any(e => Sees(e, p, a, all)));
                    string first = string.CompareOrdinal(a.Of, b.Of) < 0 ? a.Of : b.Of, second = first == a.Of ? b.Of : a.Of;
                    string key = $"{first} + {second}, normal {a.Normal:0.0}, height {middle.y:0.00}";
                    if (!found.TryGetValue(key, out var was)) was = (0f, 0f, Vector3.positiveInfinity, Vector3.negativeInfinity);
                    foreach (Vector3 p in shared) (was.low, was.high) = (Vector3.Min(was.low, p), Vector3.Max(was.high, p));
                    found[key] = (was.all + area, was.seen + (isSeen ? area : 0f), was.low, was.high);
                }
        var seen = found.Where(f => f.Value.seen > 0f).OrderByDescending(f => f.Value.seen).ToArray();
        return $"{all.Count} triangles, {eyes.Count} places of the camera, {seen.Length} pairs of two paints in sight with {seen.Sum(f => f.Value.seen):0.000} m2, {found.Count - seen.Length} out of sight\n"
            + string.Join("\n", seen.Take(30).Select(f => $"  {f.Value.seen:0.000} m2  {f.Key}  from {f.Value.low:0.00} to {f.Value.high:0.00}"));
    }

    // What of a lies under b, looked at along the normal, in the plane of a.
    static List<Vector3> Shared(Face a, Face b)
    {
        var left = new List<Vector3> { a.A, a.B, a.C };
        Vector3[] by = { b.A, b.B, b.C };
        Vector3 middle = (b.A + b.B + b.C) / 3f;
        for (int e = 0; e < 3 && left.Count > 0; e++)
        {
            Vector3 from = by[e], way = Vector3.Cross(a.Normal, by[(e + 1) % 3] - from);
            if (Vector3.Dot(way, middle - from) < 0f) way = -way;
            var next = new List<Vector3>();
            for (int i = 0; i < left.Count; i++)
            {
                Vector3 p = left[i], q = left[(i + 1) % left.Count];
                float dp = Vector3.Dot(way, p - from), dq = Vector3.Dot(way, q - from);
                if (dp >= 0f) next.Add(p);
                if (dp >= 0f != dq >= 0f) next.Add(Vector3.Lerp(p, q, dp / (dp - dq)));
            }
            left = next;
        }
        return left;
    }

    static bool Sees(Eye eye, Vector3 point, Face of, List<Face> all)
    {
        Vector3 way = point - eye.At, local = Quaternion.Inverse(eye.Turn) * way;
        float up = Mathf.Tan(eye.Wide * 0.5f * Mathf.Deg2Rad);
        if (local.z < 0.1f || Mathf.Abs(local.y) > local.z * up || Mathf.Abs(local.x) > local.z * up * 16f / 9f) return false;
        if (!of.IsTwoSided && Vector3.Dot(way, of.Normal) >= 0f) return false;
        float far = way.magnitude;
        way /= far;
        foreach (Face face in all)
        {
            float slant = Vector3.Dot(way, face.Normal);
            if (slant >= -1e-5f && !face.IsTwoSided) continue;
            float at = Vector3.Dot(face.A - eye.At, face.Normal) / slant;
            if (at <= 0.05f || at > far - Same) continue;
            Vector3 hit = eye.At + way * at;
            if (Vector3.Dot(face.Normal, Vector3.Cross(face.B - face.A, hit - face.A)) >= 0f && Vector3.Dot(face.Normal, Vector3.Cross(face.C - face.B, hit - face.B)) >= 0f && Vector3.Dot(face.Normal, Vector3.Cross(face.A - face.C, hit - face.C)) >= 0f) return false;
        }
        return true;
    }
}
