using System;
using System.Collections.Generic;
using UnityEngine;

// The music and the air of the scene that goes away: they sound on until the Mixer of the next one has them, at the same note.
public class Ringing : MonoBehaviour
{
    const float Fade = 1.5f;

    static Ringing here;

    readonly List<AudioSource> sources = new List<AudioSource>();
    readonly List<float> loud = new List<float>();
    float left, danger;
    bool isGiven;

    // How much of the music is for the new Mixer.
    public static float Share => here == null ? 1f : 1f - here.left;

    void Awake() => here = this;

    // Right before the scene goes.
    public void Take(Mixer mixer)
    {
        Stop();
        mixer.enabled = false;
        danger = mixer.Fear;
        foreach (AudioSource old in mixer.Everywhere)
        {
            if (!old.isPlaying || old.volume < 0.001f) continue;
            var source = gameObject.AddComponent<AudioSource>();
            (source.playOnAwake, source.spatialBlend, source.priority, source.clip, source.loop, source.pitch, source.volume) = (false, 0f, 0, old.clip, old.loop, old.pitch, old.volume);
            source.timeSamples = old.timeSamples;
            source.Play();
            sources.Add(source);
            loud.Add(old.volume);
            old.volume = 0f;
        }
        (left, isGiven) = (sources.Count > 0 ? 1f : 0f, false);
    }

    // From the Start of the next Mixer: its layers begin after this many seconds, where these will be by then.
    public static void Give(Mixer mixer, AudioSource[] layers, float after)
    {
        if (here == null || here.left <= 0f) return;
        foreach (AudioSource layer in layers)
        {
            AudioSource same = here.sources.Find(s => s.clip == layer.clip);
            // They all began together, so one that was silent stands where the others are.
            if (same == null) same = here.sources.Find(s => Array.Exists(layers, l => l.clip == s.clip));
            if (same != null) layer.timeSamples = (int)((same.timeSamples + (long)(after * same.clip.frequency)) % layer.clip.samples);
        }
        (mixer.Fear, mixer.Danger, here.isGiven) = (here.danger, here.danger, true);
    }

    void Update()
    {
        // Until the lids open: nothing ends in the middle.
        if (left <= 0f || !isGiven && Passage.IsShut) return;
        left = Mathf.Max(0f, left - Mathf.Min(Time.unscaledDeltaTime, 0.05f) / Fade);
        for (int i = 0; i < sources.Count; i++) sources[i].volume = loud[i] * left;
        if (left == 0f) Stop();
    }

    void Stop()
    {
        foreach (AudioSource source in sources) Destroy(source);
        sources.Clear();
        loud.Clear();
        left = 0f;
    }
}
