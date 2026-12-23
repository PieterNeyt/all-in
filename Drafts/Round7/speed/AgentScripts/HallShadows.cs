using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

// The shadow sizes of HallScene.SizeShadows in the scenes that are there now, without building them again. Castle keeps its own: CastleLamps leaves only two shadows on there.
public static class HallShadows
{
    public static string Make() => string.Join("\n", new[] { "Hall", "Hunt" }.Select(name =>
    {
        var scene = EditorSceneManager.OpenScene($"Assets/Scenes/{name}.unity");
        string sizes = HallScene.SizeShadows(scene.GetRootGameObjects().Single(o => o.name == "Hall").transform);
        EditorSceneManager.MarkSceneDirty(scene);
        return $"{name}: {sizes}, saved {EditorSceneManager.SaveScene(scene)}";
    }));
}
