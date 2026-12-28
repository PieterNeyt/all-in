using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Makes Resources/Trip/Gore from the coats of TripSkinsMaker: the same skin, torn into shreds with blood on it. After TripSkinsMaker and Gore.
public static class TripGoreMaker
{
    const string Place = "Assets/Resources/Trip/Gore.asset";
    const int Shreds = 34, Stains = 26;
    // In metres: how far blood lies on the skin, and what is too far outside a stain to be drawn.
    const float Above = 0.0015f, Outside = -0.014f;

    [MenuItem("Hotel/Trip/Gore")]
    public static string Make()
    {
        AssetDatabase.DeleteAsset(Place);
        var gore = ScriptableObject.CreateInstance<TripGore>();
        AssetDatabase.CreateAsset(gore, Place);
        gore.Bodies = TripSkins.Now.Suits.Select(Torn).ToArray();
        gore.Drop = Drop();
        foreach (Mesh mesh in gore.Bodies.SelectMany(b => new[] { b.Cloth, b.Wet }).Append(gore.Drop)) AssetDatabase.AddObjectToAsset(mesh, gore);
        (gore.Pool, gore.Splat, gore.Runs, gore.Blood) = (Film("Blood pool"), Film("Blood pool small"), Film("Blood wall weeping"), Gore.Blood());
        EditorUtility.SetDirty(gore);
        AssetDatabase.SaveAssets();
        return string.Join("\n", gore.Bodies.Select(b => $"{b.Cloth.name}: {b.Cloth.triangles.Length / 3} triangles, blood {b.Wet.triangles.Length / 3}"));
    }

    static Mesh Film(string prefab) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{prefab}.prefab").GetComponentInChildren<MeshFilter>().sharedMesh;

    static Mesh Drop()
    {
        var drop = new Sculpt();
        drop.Lathe(Paint.Of("#000000", 0.03f).With(Pattern.Plain, "#000000", 0.42f), Vector3.zero, Vector3.up, 10, new Vector2(0f, -0.0085f), new Vector2(0.006f, -0.006f), new Vector2(0.0085f, 0f), new Vector2(0.006f, 0.0085f), new Vector2(0.0025f, 0.019f), new Vector2(0f, 0.028f));
        return drop.ToMesh("Drop");
    }

    static TripGore.Body Torn(TripSkins.Suit suit)
    {
        Mesh coat = suit.Mesh;
        Vector3[] points = coat.vertices, normals = coat.normals;
        Color[] colors = coat.colors;
        List<Vector4> surfaces = new List<Vector4>(), seconds = new List<Vector4>();
        coat.GetUVs(0, surfaces);
        coat.GetUVs(2, seconds);
        int[] corners = coat.triangles;
        var chance = new System.Random(5);
        Vector3[] middles = Spread(points, Shreds), stains = Enumerable.Range(0, Stains).Select(_ => points[chance.Next(points.Length)]).ToArray();
        float[] sizes = stains.Select(_ => Mathf.Lerp(0.012f, 0.055f, Mathf.Pow((float)chance.NextDouble(), 2f))).ToArray();
        float neck = suit.Bones[1].y;

        // The lining looks inwards and is wet all over. Not round the mouth: whoever wears this opens it.
        float Wet(int i)
        {
            Vector3 p = points[i], axis = p.y > neck ? new Vector3(0f, neck + 0.17f, 0f) : new Vector3(0f, p.y, 0f);
            float mouth = (p - new Vector3(0f, neck + 0.075f, 0.11f)).magnitude - 0.085f;
            if (Vector3.Dot(normals[i], p - axis) < 0f) return Mathf.Min(mouth, 0.03f);
            return Mathf.Min(mouth, Enumerable.Range(0, Stains).Max(s => sizes[s] - (stains[s] - p).magnitude));
        }
        float[] wet = Enumerable.Range(0, points.Length).Select(Wet).ToArray();

        Mesh Piece(string name, bool isBlood)
        {
            var known = new Dictionary<(int corner, int shred), int>();
            var all = new List<(int corner, int shred)>();
            var triangles = new List<int>();
            for (int i = 0; i < corners.Length; i += 3)
            {
                int a = corners[i], b = corners[i + 1], c = corners[i + 2];
                if (isBlood && Mathf.Max(wet[a], Mathf.Max(wet[b], wet[c])) < Outside) continue;
                int shred = Nearest(middles, (points[a] + points[b] + points[c]) / 3f);
                foreach (int corner in new[] { a, b, c })
                {
                    if (!known.TryGetValue((corner, shred), out int at))
                    {
                        known[(corner, shred)] = at = all.Count;
                        all.Add((corner, shred));
                    }
                    triangles.Add(at);
                }
            }
            var mesh = new Mesh { name = coat.name + name, indexFormat = all.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(all.ConvertAll(v => points[v.corner] + normals[v.corner] * (isBlood ? Above : 0f)));
            mesh.SetNormals(all.ConvertAll(v => normals[v.corner]));
            mesh.SetUVs(0, all.ConvertAll(v => isBlood ? new Vector4(wet[v.corner], 0f, 0f, 1f) : surfaces[v.corner]));
            if (!isBlood)
            {
                mesh.SetColors(all.ConvertAll(v => colors[v.corner]));
                mesh.SetUVs(2, all.ConvertAll(v => seconds[v.corner]));
            }
            mesh.SetTriangles(triangles, 0);
            mesh.boneWeights = all.ConvertAll(v => new BoneWeight { boneIndex0 = v.shred, weight0 = 1f }).ToArray();
            mesh.bindposes = Array.ConvertAll(middles, m => Matrix4x4.Translate(-m));
            mesh.RecalculateBounds();
            return mesh;
        }
        return new TripGore.Body { Cloth = Piece(" torn", false), Wet = Piece(" blood", true), Middles = middles };
    }

    static int Nearest(Vector3[] all, Vector3 p)
    {
        int best = 0;
        for (int i = 1; i < all.Length; i++) if ((all[i] - p).sqrMagnitude < (all[best] - p).sqrMagnitude) best = i;
        return best;
    }

    // Each time the point that is furthest from those there are.
    static Vector3[] Spread(Vector3[] points, int many)
    {
        var chosen = new List<Vector3> { points[0] };
        float[] far = Array.ConvertAll(points, p => (p - points[0]).sqrMagnitude);
        while (chosen.Count < many)
        {
            Vector3 next = points[Array.IndexOf(far, far.Max())];
            chosen.Add(next);
            for (int i = 0; i < points.Length; i++) far[i] = Mathf.Min(far[i], (points[i] - next).sqrMagnitude);
        }
        return chosen.ToArray();
    }
}
