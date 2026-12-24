using System;
using System.Collections.Generic;
using UnityEngine;

// The voice and the mouth of one character. What stands between it and you is up to the Mixer. After Gait, which only lets a face breathe.
[DefaultExecutionOrder(20)]
public class Voice : MonoBehaviour
{
    static readonly List<Voice> Everybody = new List<Voice>();

    // Of the volume at 100%, because a source cannot go above 1. And what is left while a friend talks.
    const float Ordinary = 0.5f, UnderFriend = 0.35f;
    // Degrees, for whoever shouts.
    const float Nods = 11f;

    public Speaker Who;
    public Face Face;
    public AudioSource Source;

    // How loud the person talks who plays this body, 0 to 1 (TalkVoice).
    [NonSerialized] public float Talking;
    // And whether that can be heard where you are.
    [NonSerialized] public bool IsHeard;
    // How high the brows are while he speaks, 0 to 1.
    [NonSerialized] public float Brows;

    List<Plan.Syllable> syllables;
    float since, stops, ends, volume, open, room = 1f;

    public static Voice Of(Speaker who)
    {
        foreach (Voice voice in Everybody) if (voice.Who == who) return voice;
        return null;
    }

    public static bool IsFriendTalking => Everybody.Exists(v => v.IsHeard);

    float Loud => volume * Ordinary * room * Settings.Characters.Value / 10f;

    void Awake() => volume = Source.volume;

    void OnEnable() => Everybody.Add(this);

    void OnDisable() => Everybody.Remove(this);

    // The mouth and the sound stop at a share of the line. The subtitle does not know.
    public void Say(Lines.Entry entry, int variant, float share)
    {
        Line line = entry.Say(variant);
        (syllables, since, stops) = (Manner.Syllables(line), 0f, line.Length * share);
        ends = stops + (share < 1f ? 0.05f : 0.3f);
        Source.clip = Resources.Load<AudioClip>(entry.Clip(variant));
        Source.volume = Loud;
        Source.Play();
    }

    public void Hush() => ends = Mathf.Min(ends, since + 0.05f);

    void LateUpdate()
    {
        // Out of the way at once, and not back in every breath of the friend.
        bool isUnder = IsFriendTalking;
        room = Mathf.MoveTowards(room, isUnder ? UnderFriend : 1f, Time.deltaTime * (isUnder ? 6f : 0.8f));
        if (syllables == null)
        {
            Chat();
            return;
        }
        since += Time.deltaTime;
        // Softer in the last moment, so that it does not click.
        Source.volume = Loud * Mathf.Clamp01((ends - since) / 0.05f);
        bool isOver = since > ends;
        float round;
        (open, round) = since > stops ? (0f, 0f) : Plan.MouthOf(syllables, since);
        Face.Mouth.Show(open, round);
        Face.Skin.Show(open, isOver ? 0f : Brows);
        if (!isOver) return;
        Source.Stop();
        syllables = null;
    }

    void Chat()
    {
        if (Talking <= 0f && open <= 0f) return;
        // Opens faster than it shuts, so that it does not shiver.
        open = Mathf.MoveTowards(open, Talking, Time.deltaTime * (Talking > open ? 14f : 7f));
        Face.Mouth.Show(open, 0f);
        Face.Skin.Show(open, 0f);
        // It hangs on the head, and Gait puts that back every frame.
        transform.parent.localRotation *= Quaternion.Euler(-Nods * open, 0f, Nods * 0.4f * open * Mathf.Sin(Time.time * 4f));
    }
}
