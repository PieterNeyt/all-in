using System.Linq;
using UnityEditor;
using UnityEngine;

public static class Weigh
{
    // What the picture costs: triangles per kind of thing, and lights with shadows.
    public static string All()
    {
        var parts = Object.FindObjectsByType<MeshFilter>().Where(m => m.sharedMesh != null && m.TryGetComponent(out MeshRenderer r) && r.enabled && !r.forceRenderingOff && m.gameObject.activeInHierarchy);
        long Count(MeshFilter m) { long n = 0; for (int i = 0; i < m.sharedMesh.subMeshCount; i++) n += m.sharedMesh.GetIndexCount(i) / 3; return n; }
        string big = string.Join("\n", parts.GroupBy(m => m.transform.parent != null ? m.transform.parent.name + "/" + m.name : m.name).Select(g => (g.Key, sum: g.Sum(Count), n: g.Count())).OrderByDescending(g => g.sum).Take(14).Select(g => $"{g.sum / 1000,6}k  {g.n}x  {g.Key}"));
        var lamps = Object.FindObjectsByType<Light>().Where(l => l.isActiveAndEnabled).ToArray();
        return $"total {parts.Sum(Count) / 1000}k, drawn {UnityStats.triangles / 1000}k, groups with levels {Object.FindObjectsByType<LODGroup>().Length}\n{big}\nshadows: {string.Join(", ", lamps.Where(l => l.shadows != LightShadows.None).Select(l => $"{l.name} {l.type} {l.range:0}m"))}";
    }
}
