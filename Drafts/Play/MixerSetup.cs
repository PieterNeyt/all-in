using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: puts the mixer in a scene with all sounds of the castle. The menu and the opening have their own.
public static class MixerSetup
{
    public static Mixer Add()
    {
        var mixer = new GameObject("Mixer").AddComponent<Mixer>();
        mixer.Clips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Sounds" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, System.StringComparer.Ordinal)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(clip => !clip.name.StartsWith("Menu") && !clip.name.StartsWith("Opening")).ToArray();
        return mixer;
    }
}
