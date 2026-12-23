using UnityEditor;
using UnityEngine;

// Editor: makes the prefab of the dark between two parts, with its two sounds.
public static class PassageSetup
{
    [MenuItem("Hotel/Passage prefab")]
    public static void MakePrefab()
    {
        AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/{name}.wav") ?? throw new System.IO.FileNotFoundException(name);
        var made = new GameObject("Passage");
        var passage = made.AddComponent<Passage>();
        (passage.Door, passage.Stone) = (Clip("Door shuts"), Clip("Far dragging"));
        PrefabUtility.SaveAsPrefabAsset(made, "Assets/Resources/Passage.prefab");
        Object.DestroyImmediate(made);
    }
}
