using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor: puts the mixer in a scene with all sounds of the castle. The menu and the opening have their own.
public static class MixerSetup
{
    public static Mixer Add()
    {
        var mixer = new GameObject("Mixer").AddComponent<Mixer>();
        mixer.Clips = Clips();
        return mixer;
    }

    // Only the sounds again in every scene that has a mixer, after new ones were made.
    public static string Refresh()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Not while the game runs.");
        if (EditorSceneManager.GetActiveScene().isDirty) throw new System.InvalidOperationException("Save the open scene first.");
        AudioClip[] clips = Clips();
        string report = clips.Length + " sounds";
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            var open = EditorSceneManager.OpenScene(scene.path);
            var mixer = Object.FindAnyObjectByType<Mixer>();
            if (mixer == null) continue;
            mixer.Clips = clips;
            EditorUtility.SetDirty(mixer);
            EditorSceneManager.SaveScene(open);
            report += ", " + open.name;
        }
        return report;
    }

    static AudioClip[] Clips()
    {
        string[] paths = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Sounds" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, System.StringComparer.Ordinal).ToArray();
        foreach (string path in paths) Unpack(path);
        return paths.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(clip => !clip.name.StartsWith("Menu") && !clip.name.StartsWith("Opening")).ToArray();
    }

    // What Mixer.Prepare asks for may not hold up a frame.
    static void Unpack(string path)
    {
        string group = Mixer.Group(System.IO.Path.GetFileNameWithoutExtension(path));
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        if (importer.loadInBackground || !TripSounds.Names.Contains(group) && !RitualScene.Names.Contains(group) && !SoulCage.Sounds.Contains(group) && !ChaseMusic.Sounds.Contains(group) && !WoodsSoundScore.All.Contains(group) && group != LastDayTune.Hit && !LastDayTune.Names.Concat(TripTune.Names).Any(names => names.Contains(group))) return;
        importer.loadInBackground = true;
        importer.SaveAndReimport();
    }
}
