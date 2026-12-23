using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Makes an empty stage of a scene of the game, only in memory: rooms, lamps and light stay, everything that plays goes. The scene on the disk is never written.
public static class TrailerSet
{
    public const string Eye = "Trailer eye";
    const string Key = "Trailer set is open";
    static readonly HashSet<Type> Kept = new HashSet<Type> { typeof(Room), typeof(RoomLight), typeof(Air), typeof(Flicker), typeof(Ground), typeof(Glass), typeof(Written), typeof(Leaves), typeof(TornSeam) };

    public static bool IsOpen => SessionState.GetBool(Key, false);

    public static string Open(string set)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
        if (!IsOpen && EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("The open scene has changes. Save it first.");
        SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene($"Assets/Scenes/{set}.unity");
        // The opening film poses everything by itself.
        if (set == "Arrival") return set;

        Camera seen = All<Camera>().FirstOrDefault(c => c.CompareTag("MainCamera"));
        if (seen == null) throw new InvalidOperationException($"{set} has no main camera.");
        GameObject eye = Object.Instantiate(seen.gameObject);
        eye.name = Eye;
        while (eye.transform.childCount > 0) Object.DestroyImmediate(eye.transform.GetChild(0).gameObject);
        eye.SetActive(true);

        foreach (Unease hall in All<Unease>()) hall.Figure.SetActive(false);
        foreach (DiningDoors doors in All<DiningDoors>())
        {
            doors.Waiting.SetActive(true);
            doors.Served.SetActive(false);
        }
        foreach (Component gone in All<Gait>().Cast<Component>().Concat(All<Player>()).Concat(All<Canvas>())) gone.gameObject.SetActive(false);
        // The spare walls of the castle wait in the middle of the bedroom until a door needs one.
        foreach (Transform spare in All<Transform>().Where(o => o.name == "Nook" || o.name == "Wall with a vent" || o.name == "Wall" && o.Find("Castle bare wall") != null)) spare.gameObject.SetActive(false);
        foreach (AudioSource sound in All<AudioSource>()) sound.enabled = false;

        // What another script needs can only go after that one.
        for (int before = -1; ;)
        {
            MonoBehaviour[] left = All<MonoBehaviour>().Where(m => m.GetType().Namespace == null && !Kept.Contains(m.GetType())).ToArray();
            if (left.Length == 0) return set;
            if (left.Length == before) throw new InvalidOperationException("Cannot take away " + string.Join(", ", left.Select(m => m.GetType().Name).Distinct()));
            before = left.Length;
            foreach (MonoBehaviour script in left) if (!IsNeeded(script)) Object.DestroyImmediate(script);
        }
    }

    // Back to the game, without a trace.
    public static string Close()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
        if (IsOpen) EditorSceneManager.OpenScene("Assets/Scenes/Castle.unity");
        SessionState.SetBool(Key, false);
        return "closed";
    }

    static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include);

    static bool IsNeeded(Component script) => script.GetComponents<Component>().Any(other => other != null && other != script
        && other.GetType().GetCustomAttributes(typeof(RequireComponent), true).Cast<RequireComponent>().Any(r => new[] { r.m_Type0, r.m_Type1, r.m_Type2 }.Any(t => t != null && t.IsInstanceOfType(script))));
}

// An empty stage must never be saved over the game.
public class TrailerGuard : AssetModificationProcessor
{
    static string[] OnWillSaveAssets(string[] paths) => TrailerSet.IsOpen ? paths.Where(p => !p.EndsWith(".unity", StringComparison.Ordinal)).ToArray() : paths;
}
