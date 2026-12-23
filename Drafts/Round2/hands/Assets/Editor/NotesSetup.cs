using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor: the secret notes of the host, for the open hall. HallScene does the same when it makes the hall again.
public static class NotesSetup
{
    [MenuItem("Hotel/Parts/Secret notes")]
    public static void Add()
    {
        foreach (SecretNotes old in Object.FindObjectsByType<SecretNotes>()) Object.DestroyImmediate(old.gameObject);
        var notes = new GameObject("Secret notes").AddComponent<SecretNotes>();
        (notes.Castle, notes.Bell) = (Object.FindAnyObjectByType<Fixed>(), Object.FindAnyObjectByType<Bell>());
        EditorSceneManager.MarkSceneDirty(notes.gameObject.scene);
    }
}
