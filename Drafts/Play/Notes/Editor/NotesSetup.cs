using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor: the small paper of the host, for the open hall. HallScene does the same when it makes the hall again.
public static class NotesSetup
{
    [MenuItem("Hotel/Parts/Secret notes")]
    public static void Add()
    {
        foreach (SecretNotes old in Object.FindObjectsByType<SecretNotes>()) Object.DestroyImmediate(old.gameObject);
        var notes = new GameObject("Secret notes").AddComponent<SecretNotes>();
        notes.Sheet = ((GameObject)PrefabUtility.InstantiatePrefab(Sheet())).transform;
        notes.Sheet.SetParent(notes.transform, false);
        foreach (Renderer part in notes.Sheet.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        (notes.Castle, notes.Bell, notes.Clay) = (Object.FindAnyObjectByType<Fixed>(), Object.FindAnyObjectByType<Bell>(), Model.Clay());
        notes.Sheet.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(notes.gameObject.scene);
    }

    // Folded twice and opened again.
    static GameObject Sheet()
    {
        var model = new Model("Secret note");
        var s = new Sculpt();
        Paint paper = Paint.Of("#d9c9a4", 0.12f), back = Paint.Of("#b7a57c", 0.12f);
        foreach (float side in new[] { -1f, 1f })
            s.Sheet(side < 0f ? paper : back, (r, c) =>
            {
                float x = Mathf.Lerp(-0.055f, 0.055f, c), y = Mathf.Lerp(-0.075f, 0.075f, r);
                // Up from the folds, and never quite straight at the edge.
                float bend = Mathf.Abs(x) * 0.02f + Mathf.Abs(y) * 0.015f;
                return (new Vector3(x + 0.0006f * Mathf.Sin(y * 90f), y, bend + side * 0.0002f), new Vector3(-Mathf.Sign(x) * 0.1f * -side, 0f, side).normalized);
            }, 13, 11);
        model.Part("Paper", null, Vector3.zero, s);
        return model.Save();
    }
}
