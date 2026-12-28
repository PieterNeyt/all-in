using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Points without a direction, or with a number that is none: one pixel of that makes the glow burst.
public static class BadPoints
{
    static bool IsBad(float x) => float.IsNaN(x) || float.IsInfinity(x);
    public static string Run(string folder, string part)
    {
        var told = new StringBuilder("\n");
        int seen = 0;
        foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains(part)))
        {
            GameObject thing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var meshes = thing.GetComponentsInChildren<MeshFilter>(true).Select(f => (f.name, f.sharedMesh)).Concat(thing.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s => (s.name, s.sharedMesh)));
            foreach ((string name, Mesh mesh) in meshes)
            {
                if (mesh == null) continue;
                seen++;
                int flat = mesh.normals.Count(n => !(n.sqrMagnitude > 0.01f)), lost = mesh.vertices.Count(v => IsBad(v.x) || IsBad(v.y) || IsBad(v.z)), hue = mesh.colors.Count(c => IsBad(c.r) || IsBad(c.g) || IsBad(c.b) || c.r < 0f || c.g < 0f || c.b < 0f || c.maxColorComponent > 20f);
                int side = 0;
                for (int i = 0; i < 8; i++)
                {
                    var uv = new System.Collections.Generic.List<Vector4>();
                    mesh.GetUVs(i, uv);
                    side += uv.Count(u => IsBad(u.x) || IsBad(u.y) || IsBad(u.z) || IsBad(u.w));
                }
                if (flat + lost + hue + side > 0) told.AppendLine($"{path} {name}: {flat} without direction, {lost} nowhere, {hue} colours, {side} uv, of {mesh.vertexCount}");
            }
        }
        return seen + " meshes" + told;
    }
}
