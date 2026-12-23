using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// The light of the hall does not bake: which model is to blame? Halves the list until one is left. Never saves.
public static class BakeFind
{
    static async Task<bool> Bakes(MeshRenderer[] all, HashSet<string> with)
    {
        foreach (MeshRenderer r in all) GameObjectUtility.SetStaticEditorFlags(r.gameObject, with.Contains(NameOf(r)) ? (StaticEditorFlags)~0 : 0);
        if (!AdaptiveProbeVolumes.BakeAsync()) return false;
        float begun = (float)EditorApplication.timeSinceStartup;
        while (AdaptiveProbeVolumes.isRunning && EditorApplication.timeSinceStartup - begun < 9f) await Task.Yield();
        bool isFine = AdaptiveProbeVolumes.isRunning;
        if (isFine) { AdaptiveProbeVolumes.Cancel(); while (AdaptiveProbeVolumes.isRunning) await Task.Yield(); }
        return isFine;
    }

    static string NameOf(MeshRenderer r) => r.GetComponent<MeshFilter>().sharedMesh.name;

    public static async Task<string> Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Hall.unity");
        var log = new StringBuilder();
        MeshRenderer[] all = Object.FindObjectsByType<MeshRenderer>().Where(r => r.gameObject.isStatic).ToArray();
        string[] names = all.Select(NameOf).Distinct().OrderBy(n => n).ToArray();
        log.AppendLine($"{all.Length} static parts, {names.Length} meshes");
        log.AppendLine($"nothing: {await Bakes(all, new HashSet<string>())}");
        while (names.Length > 1)
        {
            string[] half = names.Take(names.Length / 2).ToArray(), rest = names.Skip(names.Length / 2).ToArray();
            bool isFine = await Bakes(all, new HashSet<string>(half));
            log.AppendLine($"{half.Length} ({half[0]} .. {half[half.Length - 1]}) bakes {isFine}");
            names = isFine ? rest : half;
        }
        bool last = await Bakes(all, new HashSet<string>(names));
        log.AppendLine($"left: {names[0]}, alone bakes {last}");
        foreach (MeshRenderer r in all.Where(r => NameOf(r) == names[0]))
        {
            Mesh m = r.GetComponent<MeshFilter>().sharedMesh;
            log.AppendLine($"{r.transform.parent.name}/{r.name}: {m.vertexCount} points, parts {string.Join(",", Enumerable.Range(0, m.subMeshCount).Select(i => m.GetIndexCount(i)))}, materials {string.Join(",", r.sharedMaterials.Select(x => x == null ? "none" : x.name))}, scale {r.transform.lossyScale}, bounds {m.bounds}");
        }
        return log.ToString();
    }
}
