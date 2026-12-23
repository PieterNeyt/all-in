using System.Threading.Tasks; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
// A tiny room, to see on which chip the light is worked out before the hall gets its turn.
public static class BakeTest
{
    const string ScenePath = "Assets/Scenes/Bake test.unity", SetPath = "Assets/Settings/Bake test.asset";
    public static async Task<string> Run()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        foreach (var (at, size) in new[] { (new Vector3(0, -0.5f, 0), new Vector3(6, 1, 6)), (new Vector3(-3, 1.5f, 0), new Vector3(0.3f, 3, 6)) })
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = at; box.transform.localScale = size;
            GameObjectUtility.SetStaticEditorFlags(box, (StaticEditorFlags)~0);
            box.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
        }
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.position = new Vector3(0, 2, 0); lamp.intensity = 20; lamp.lightmapBakeType = LightmapBakeType.Mixed;
        var volume = new GameObject("V").AddComponent<ProbeVolume>();
        volume.mode = ProbeVolume.Mode.Local; volume.size = new Vector3(6, 4, 6); volume.transform.position = Vector3.up * 1.5f;
        #pragma warning disable 618
        Lightmapping.lightingSettings = new LightingSettings { lightmapper = LightingSettings.Lightmapper.ProgressiveCPU, bakedGI = true, realtimeGI = false, directSampleCount = 8, indirectSampleCount = 32, environmentSampleCount = 8, lightProbeSampleCountMultiplier = 1f, maxBounces = 2 };
        #pragma warning restore 618
        AssetDatabase.DeleteAsset(SetPath);
        var set = ScriptableObject.CreateInstance<ProbeVolumeBakingSet>();
        AssetDatabase.CreateAsset(set, SetPath);
        EditorSceneManager.SaveScene(scene, ScenePath);
        set.TryAddScene(AssetDatabase.AssetPathToGUID(ScenePath));
        ProbeReferenceVolume.instance.SetActiveBakingSet(set);
        EditorSceneManager.SaveScene(scene, ScenePath);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        if (!AdaptiveProbeVolumes.BakeAsync()) return "did not start";
        while (AdaptiveProbeVolumes.isRunning) await Task.Yield();
        return $"baked {set.HasBakedData()}, {watch.Elapsed.TotalSeconds:F1} s, baker {UnityEditor.Rendering.EditorGraphicsSettings.defaultLightBaker}, lightmapper {Lightmapping.lightingSettings.lightmapper}";
    }
}
