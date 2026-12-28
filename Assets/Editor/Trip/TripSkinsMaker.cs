using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Makes Resources/Trip/Skins from the finished friends: heads that swell, cards that fold, and a coat with a zipper.
public static partial class TripSkinsMaker
{
    const string Place = "Assets/Resources/Trip/Skins.asset";
    // By number of the Speaker.
    static readonly string[] Models = { "2 The big one", "1 The IT nerd", "3 The tiny tourist", "4 The gym bro" };

    static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);

    public static string Make()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Place));
        AssetDatabase.DeleteAsset(Place);
        var skins = ScriptableObject.CreateInstance<TripSkins>();
        AssetDatabase.CreateAsset(skins, Place);
        skins.Clay = Model.Clay();
        skins.Friends = Array.ConvertAll(Models, m => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{m}.prefab"));
        (skins.Heads, skins.Cards, skins.Suits) = (new TripSkins.Head[4], new TripSkins.Card[4], new TripSkins.Suit[4]);
        string told = "";
        for (int i = 0; i < 4; i++)
        {
            GameObject friend = Object.Instantiate(skins.Friends[i]);
            friend.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            skins.Heads[i] = BalloonOf(friend.transform, Models[i]);
            skins.Suits[i] = SuitOf(friend.transform, Models[i]);
            skins.Cards[i] = CardOf(friend.transform, Models[i]);
            foreach (Mesh mesh in new[] { skins.Heads[i].Mesh, skins.Suits[i].Mesh, skins.Cards[i].Mesh }) AssetDatabase.AddObjectToAsset(mesh, skins);
            told += $"{Models[i]}: balloon {skins.Heads[i].Mesh.triangles.Length / 3}, coat {skins.Suits[i].Mesh.triangles.Length / 3}, card {skins.Cards[i].Mesh.triangles.Length / 3} with {skins.Cards[i].Flaps.Length} flaps\n";
            Object.DestroyImmediate(friend);
        }
        Small(skins);
        foreach (Mesh mesh in new[] { skins.Knot, skins.Cord, skins.Tooth, skins.Slider, skins.Tab }) AssetDatabase.AddObjectToAsset(mesh, skins);
        EditorUtility.SetDirty(skins);
        AssetDatabase.SaveAssets();
        return told;
    }

    static void Small(TripSkins skins)
    {
        Paint brass = Paint.Of("#c08a2c", 0.72f, 0.85f), dark = Paint.Of("#7a5418", 0.6f, 0.8f), tape = Paint.Of("#17120f", 0.05f), string1 = Paint.Of("#cfc2a4", 0.15f);
        // Where a balloon is tied: a pinched neck and a rolled lip.
        var knot = new Sculpt();
        knot.Lathe(Paint.Of("#7c4038", 0.75f), Vector3.zero, Vector3.up, 14, new Vector2(0f, 0f), new Vector2(0.03f, 0.001f), new Vector2(0.036f, 0.006f), new Vector2(0.03f, 0.011f), new Vector2(0.012f, 0.018f), new Vector2(0.01f, 0.026f), new Vector2(0.018f, 0.04f), new Vector2(0.034f, 0.062f));
        skins.Knot = knot.ToMesh("Knot");
        var cord = new Sculpt();
        cord.Lathe(string1, Vector3.zero, Vector3.forward, 6, new Vector2(0.0036f, -0.04f), new Vector2(0.0036f, 1.04f));
        skins.Cord = cord.ToMesh("Cord");
        // One tooth with its own piece of tape. The seam is at x 0, up is outside.
        var tooth = new Sculpt();
        tooth.Box(tape, V(-0.011f, 0f, 0f), V(0.011f, 0.0014f, 0.0075f), 0.0005f, null, 1);
        tooth.Box(brass, V(-0.003f, 0.0026f, 0f), V(0.0062f, 0.003f, 0.0032f), 0.0012f, null, 1);
        tooth.Box(brass, V(0.0038f, 0.003f, 0f), V(0.0022f, 0.0024f, 0.0022f), 0.001f, null, 1);
        skins.Tooth = tooth.ToMesh("Tooth");
        // Runs along -z, up is outside.
        var slider = new Sculpt();
        slider.Prism(brass, V(0f, 0.002f, 0f), new Vector2(0.017f, 0.021f), V(0f, 0.013f, 0f), new Vector2(0.0125f, 0.017f));
        slider.Box(dark, V(0f, 0.0165f, 0f), V(0.0045f, 0.0045f, 0.012f), 0.002f, null, 1);
        skins.Slider = slider.ToMesh("Slider");
        // Hangs from the origin along -z.
        var tab = new Sculpt();
        tab.Hoop(brass, V(0f, 0f, -0.006f), 0.0085f, 0.0022f);
        tab.Box(brass, V(0f, 0f, -0.04f), V(0.0095f, 0.0022f, 0.028f), 0.002f, null, 1);
        tab.Box(dark, V(0f, 0.0022f, -0.046f), V(0.006f, 0.0008f, 0.016f), 0.0005f, null, 1);
        skins.Tab = tab.ToMesh("Tab");
    }

    static Transform Named(Transform root, string name) => Array.Find(root.GetComponentsInChildren<Transform>(true), t => t.name == name);

    static IEnumerable<MeshFilter> PartsOf(Transform joint) => joint.GetComponentsInChildren<MeshFilter>();

    // ---- A head that becomes a balloon

    const int Shreds = 18;
    static readonly Vector3 Middle = new Vector3(0f, 0.17f, 0f);

    // As round as rubber gets: what stuck out is still there, but pulled wide. Below it runs out into the neck of a balloon.
    static Vector3 Swollen(Vector3 p)
    {
        Vector3 way = p - Middle;
        float far = way.magnitude;
        if (far < 1e-4f) return p;
        way /= far;
        float low = Mathf.Clamp01((-way.y - 0.55f) / 0.45f), round = 0.172f + 0.3f * (Mathf.Min(far, 0.2f) - 0.125f) * (1f - low);
        return Middle + Vector3.Scale(way, new Vector3(1f, 1.06f, 1f)) * (round * (1f + 0.62f * low * low * low));
    }

    static Vector3 Even(int i, int many)
    {
        float y = 1f - 2f * (i + 0.5f) / many, flat = Mathf.Sqrt(1f - y * y);
        return new Vector3(Mathf.Cos(i * 2.39996f) * flat, y, Mathf.Sin(i * 2.39996f) * flat);
    }

    static TripSkins.Head BalloonOf(Transform friend, string name)
    {
        Transform head = Named(friend, "Head");
        List<Vector3> rest = new List<Vector3>(), open = new List<Vector3>(), normals = new List<Vector3>();
        List<Color> colors = new List<Color>();
        List<Vector4> surfaces = new List<Vector4>(), seconds = new List<Vector4>();
        List<int> triangles = new List<int>(), patches = new List<int>();
        foreach (MeshFilter part in PartsOf(head))
        {
            Mesh mesh = part.sharedMesh;
            Matrix4x4 to = head.worldToLocalMatrix * part.transform.localToWorldMatrix;
            Vector3[] points = mesh.vertices, turned = mesh.normals, moved = new Vector3[points.Length];
            if (mesh.blendShapeCount > 0) mesh.GetBlendShapeFrameVertices(0, 0, moved, null, null);
            Color[] paint = mesh.colors;
            List<Vector4> first = new List<Vector4>(), second = new List<Vector4>();
            mesh.GetUVs(0, first);
            mesh.GetUVs(2, second);
            var known = new Dictionary<(int, int), int>();
            int[] corners = mesh.GetTriangles(0, Mathf.Min(1, mesh.lodCount - 1), true);
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 centre = to.MultiplyPoint3x4((points[corners[i]] + points[corners[i + 1]] + points[corners[i + 2]]) / 3f) - Middle;
                int patch = Enumerable.Range(0, Shreds).OrderByDescending(s => Vector3.Dot(Even(s, Shreds), centre)).First();
                for (int k = 0; k < 3; k++)
                {
                    int c = corners[i + k];
                    if (!known.TryGetValue((c, patch), out int at))
                    {
                        known[(c, patch)] = at = rest.Count;
                        rest.Add(to.MultiplyPoint3x4(points[c]));
                        open.Add(to.MultiplyPoint3x4(points[c] + moved[c]));
                        normals.Add(to.MultiplyVector(turned[c]).normalized);
                        colors.Add(paint[c]);
                        surfaces.Add(first[c]);
                        seconds.Add(second[c]);
                        patches.Add(patch);
                    }
                    triangles.Add(at);
                }
            }
        }
        Vector3[] swollen = rest.ConvertAll(Swollen).ToArray();
        // Smooth over everything that lies on the same spot.
        var sums = new Dictionary<(int, int, int), Vector3>();
        (int, int, int) Spot(Vector3 p) => (Mathf.RoundToInt(p.x * 3000f), Mathf.RoundToInt(p.y * 3000f), Mathf.RoundToInt(p.z * 3000f));
        for (int i = 0; i < triangles.Count; i += 3)
        {
            Vector3 a = swollen[triangles[i]], b = swollen[triangles[i + 1]], c = swollen[triangles[i + 2]], normal = Vector3.Cross(b - a, c - a);
            foreach (Vector3 p in new[] { a, b, c }) sums[Spot(p)] = (sums.TryGetValue(Spot(p), out Vector3 sum) ? sum : Vector3.zero) + normal;
        }
        var made = new Mesh { name = name + " balloon" };
        made.SetVertices(rest);
        made.SetNormals(normals);
        made.SetColors(colors);
        made.SetUVs(0, surfaces);
        made.SetUVs(2, seconds);
        made.SetTriangles(triangles, 0);
        Vector3[] Apart(Func<int, Vector3> to, Func<int, Vector3> from) => Enumerable.Range(0, rest.Count).Select(i => to(i) - from(i)).ToArray();
        made.AddBlendShapeFrame("Swell", 100f, Apart(i => swollen[i], i => rest[i]), Apart(i => Vector3.Lerp(sums[Spot(swollen[i])].normalized, (swollen[i] - Middle).normalized, 0.45f).normalized, i => normals[i]), null);
        made.AddBlendShapeFrame("Open", 100f, Apart(i => open[i], i => rest[i]), null, null);
        made.AddBlendShapeFrame("Open swollen", 100f, Apart(i => Swollen(open[i]), i => swollen[i]), null, null);
        made.RecalculateBounds();
        var middles = new Vector3[Shreds];
        for (int s = 0; s < Shreds; s++) middles[s] = Middle + Even(s, Shreds) * 0.172f;
        return new TripSkins.Head { Mesh = made, Patch = patches.ToArray(), Middles = middles };
    }
}
