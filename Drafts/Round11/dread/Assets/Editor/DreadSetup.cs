using System;
using UnityEditor;
using UnityEditor.SceneManagement;

// Editor: puts what is not right in the scene of the nights without making that scene again.
public static class DreadSetup
{
    [MenuItem("Hotel/Parts/Dread")]
    public static void Add() => UnityEngine.Debug.Log(Put());

    public static string Put()
    {
        string sounds = DreadSound.Make();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Night.unity");
        var hunter = UnityEngine.Object.FindAnyObjectByType<Hunter>();
        if (hunter == null) throw new InvalidOperationException("The night has no hunter.");
        if (hunter.GetComponent<Dread>() == null) hunter.gameObject.AddComponent<Dread>();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return sounds + "\n" + MixerSetup.Refresh();
    }
}
