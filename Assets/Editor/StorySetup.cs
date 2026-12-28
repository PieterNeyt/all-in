using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: voices, sounds, and whether somebody fits in a place.
public static class StorySetup
{
    public static AudioClip Clip(string name)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/{name}.wav");
        if (clip == null) throw new FileNotFoundException($"There is no sound {name}.");
        return clip;
    }

    public static AudioSource Sound(GameObject on, float near)
    {
        var source = on.AddComponent<AudioSource>();
        (source.playOnAwake, source.spatialBlend, source.dopplerLevel, source.minDistance, source.maxDistance) = (false, 1f, 0f, near, 25f);
        return source;
    }

    public static void AddVoice(Gait gait, Speaker who)
    {
        var mouth = new GameObject("Voice");
        mouth.transform.SetParent(gait.Walker.Head, false);
        var voice = mouth.AddComponent<Voice>();
        (voice.Who, voice.Face, voice.Source) = (who, gait.Face, Sound(mouth, 1.5f));
    }

        // Better now than halfway through the game: a person has to fit here, on a floor.
    public static void Check(Transform point)
    {
        (string name, Vector3 place) = (point.name, point.position);
        Physics.SyncTransforms();
        if (!Physics.Raycast(place + Vector3.up * 0.6f, Vector3.down, 1.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) throw new InvalidOperationException($"No floor under {name} at {place}.");
        Collider[] inside = Physics.OverlapCapsule(place + Vector3.up * 0.75f, place + Vector3.up * 1.5f, 0.28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(c => !(c is CharacterController)).ToArray();
        if (inside.Length > 0) throw new InvalidOperationException($"{name} at {place} stands in {string.Join(", ", inside.Select(c => c.name))}.");
    }
}
