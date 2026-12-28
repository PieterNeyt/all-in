using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Many parts in one skinned mesh, each stuck to a joint.
public class TripPile
{
    readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
    readonly List<Color> colors = new List<Color>();
    readonly List<Vector4> surfaces = new List<Vector4>(), seconds = new List<Vector4>();
    readonly List<BoneWeight> weights = new List<BoneWeight>();
    readonly List<int> triangles = new List<int>();
    readonly string[] shapes;
    readonly List<Vector3>[] moves, turns;

    public TripPile(params string[] shapes)
    {
        this.shapes = shapes;
        moves = Array.ConvertAll(shapes, _ => new List<Vector3>());
        turns = Array.ConvertAll(shapes, _ => new List<Vector3>());
    }

    public static BoneWeight On(int joint) => new BoneWeight { boneIndex0 = joint, weight0 = 1f };
    public static BoneWeight Between(int a, int b, float share) => new BoneWeight { boneIndex0 = a, weight0 = 1f - share, boneIndex1 = b, weight1 = share };

    // The finest level with no more triangles than this. Named: which of its own shapes belongs to mine.
    public void Add(Mesh mesh, int most, Matrix4x4 into, Func<Vector3, BoneWeight> joint, Func<string, string> named = null)
    {
        int level = 0;
        while (level < mesh.lodCount - 1 && mesh.GetIndexCount(0, level) / 3 > most) level++;
        int[] corners = mesh.GetIndices(0, level, true);
        Vector3[] at = mesh.vertices, normal = mesh.normals;
        Color[] color = mesh.colors;
        var surface = new List<Vector4>();
        var second = new List<Vector4>();
        mesh.GetUVs(0, surface);
        mesh.GetUVs(2, second);
        Vector3[][] moved = new Vector3[shapes.Length][], turned = new Vector3[shapes.Length][];
        for (int s = 0; s < shapes.Length; s++)
        {
            int shape = mesh.GetBlendShapeIndex(named == null ? shapes[s] : named(shapes[s]));
            if (shape < 0) continue;
            (moved[s], turned[s]) = (new Vector3[at.Length], new Vector3[at.Length]);
            mesh.GetBlendShapeFrameVertices(shape, 0, moved[s], turned[s], null);
        }
        var place = new Dictionary<int, int>();
        foreach (int corner in corners)
        {
            if (!place.TryGetValue(corner, out int now))
            {
                place[corner] = now = points.Count;
                points.Add(into.MultiplyPoint3x4(at[corner]));
                normals.Add(into.MultiplyVector(normal[corner]).normalized);
                colors.Add(color[corner]);
                surfaces.Add(surface[corner]);
                seconds.Add(second[corner]);
                weights.Add(joint(at[corner]));
                for (int s = 0; s < shapes.Length; s++)
                {
                    moves[s].Add(moved[s] == null ? Vector3.zero : into.MultiplyVector(moved[s][corner]));
                    turns[s].Add(moved[s] == null ? Vector3.zero : into.rotation * turned[s][corner]);
                }
            }
            triangles.Add(now);
        }
    }

    public Mesh ToMesh(string name, Transform[] joints, Transform root)
    {
        var mesh = new Mesh { name = name, indexFormat = points.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetUVs(0, surfaces);
        mesh.SetUVs(2, seconds);
        mesh.SetTriangles(triangles, 0);
        mesh.boneWeights = weights.ToArray();
        mesh.bindposes = Array.ConvertAll(joints, j => j.worldToLocalMatrix * root.localToWorldMatrix);
        for (int s = 0; s < shapes.Length; s++) mesh.AddBlendShapeFrame(shapes[s], 100f, moves[s].ToArray(), turns[s].ToArray(), null);
        mesh.RecalculateBounds();
        Slim.Levels(mesh, 1f, Array.ConvertAll(moves, m => points.Zip(m, (p, move) => p + move).ToArray()));
        return mesh;
    }

    // A child that draws the mesh on these joints.
    public static SkinnedMeshRenderer Hang(Mesh mesh, Transform[] joints, Transform root)
    {
        var skin = new GameObject("Skin").AddComponent<SkinnedMeshRenderer>();
        skin.transform.SetParent(root, false);
        (skin.sharedMesh, skin.bones, skin.sharedMaterial, skin.quality, skin.skinnedMotionVectors) = (mesh, joints, Model.Clay(), SkinQuality.Bone2, false);
        Bounds bounds = mesh.bounds;
        bounds.Expand(0.7f);
        skin.localBounds = bounds;
        return skin;
    }
}
