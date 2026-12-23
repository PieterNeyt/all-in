using System.Collections.Generic;
using UnityEngine;

// The voice and the mouth of one character. After Gait, which only lets a face breathe.
[DefaultExecutionOrder(20)]
public class Voice : MonoBehaviour
{
    static readonly List<Voice> Everybody = new List<Voice>();

    public Speaker Who;
    public Face Face;
    public AudioSource Source;
    public AudioLowPassFilter Door; // on the same object, off unless somebody is behind a door

    List<Plan.Syllable> syllables;
    float since, stops, ends, volume;

    public static Voice Of(Speaker who) => Everybody.Find(v => v.Who == who);

    void Awake() => volume = Source.volume;

    void OnEnable() => Everybody.Add(this);

    void OnDisable() => Everybody.Remove(this);

    // The mouth and the sound stop at a share of the line. The subtitle does not know.
    public void Say(Lines.Entry entry, int variant, float share)
    {
        Line line = entry.Say(variant);
        (syllables, since, stops) = (Plan.Syllables(line), 0f, line.Length * share);
        ends = stops + (share < 1f ? 0.05f : 0.3f);
        Source.clip = Resources.Load<AudioClip>(entry.Clip(variant));
        Source.volume = volume;
        Source.Play();
    }

    void LateUpdate()
    {
        if (syllables == null) return;
        since += Time.deltaTime;
        // Softer in the last moment, so that it does not click.
        Source.volume = volume * Mathf.Clamp01((ends - since) / 0.05f);
        bool isOver = since > ends;
        (float open, float round) = since > stops ? (0f, 0f) : Plan.MouthOf(syllables, since);
        Face.Mouth.Show(open, round);
        Face.Skin.Show(open, 0f);
        if (!isOver) return;
        Source.Stop();
        syllables = null;
    }
}
