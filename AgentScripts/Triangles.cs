using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Where the triangles of a scene are: per level of detail, and what weighs the most.
public static class Triangles
{
    public static string Of(string scene)
    {
        EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity");
        var told = new StringBuilder(scene + "\n");
        var all = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).Select(r => (r, mesh: r.GetComponent<MeshFilter>()?.sharedMesh)).Where(p => p.mesh != null).ToArray();
        foreach (var kind in all.GroupBy(p => p.r.shadowCastingMode))
            told.AppendLine($"{kind.Key}: {kind.Count()} parts, {kind.Sum(p => Count(p.mesh, 0)) / 1000}k at full, {kind.Sum(p => Count(p.mesh, p.mesh.lodCount - 1)) / 1000}k at the lowest, without levels {kind.Where(p => p.mesh.lodCount < 2).Sum(p => Count(p.mesh, 0)) / 1000}k");
        told.AppendLine("SEEN, by name: full, lowest, times");
        foreach (var g in all.Where(p => p.r.shadowCastingMode != ShadowCastingMode.ShadowsOnly).GroupBy(p => Named(p.r.transform)).OrderByDescending(g => g.Sum(p => Count(p.mesh, 0))).Take(32))
            told.AppendLine($"  {g.Key,-52} {g.Sum(p => Count(p.mesh, 0)) / 1000,5}k {g.Sum(p => Count(p.mesh, p.mesh.lodCount - 1)) / 1000,5}k x{g.Count()}  {g.First().mesh.bounds.size:0.0}");
        told.AppendLine("SHADOWS, by name: triangles in one face");
        foreach (var g in all.Where(p => p.r.shadowCastingMode != ShadowCastingMode.Off).GroupBy(p => Named(p.r.transform)).OrderByDescending(g => g.Sum(Shadow)).Take(24))
            told.AppendLine($"  {g.Key,-52} {g.Sum(Shadow) / 1000,5}k of {g.Sum(p => Count(p.mesh, 0)) / 1000}k x{g.Count()}");
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Where(l => l.shadows != LightShadows.None))
            told.AppendLine($"shadow lamp {l.name} {l.type} {l.range:0.0} m on {l.isActiveAndEnabled}");
        return told.ToString();
    }

    static long Shadow((MeshRenderer r, Mesh mesh) p) => Count(p.mesh, p.r.forceMeshLod >= 0 ? p.r.forceMeshLod : 0);
    static long Count(Mesh mesh, int level) => Enumerable.Range(0, mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i, level) / 3);
    static string Named(Transform t) => (t.parent != null && t.parent.parent != null ? t.parent.parent.name + "/" : "") + (t.parent != null ? t.parent.name + "/" : "") + t.name;
}
