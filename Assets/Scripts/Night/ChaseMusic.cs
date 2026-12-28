using System;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// The music while he runs after somebody. Tension says every frame for whom and how near; the pieces come from ChaseSound.
public class ChaseMusic : MonoBehaviour
{
    // From the host to the demon.
    static readonly string[] pieces = { "Chase heart", "Chase clock", "Chase organ", "Chase drums", "Chase demon" };
    const int Whole = 4;
    // Seconds: before he has really lost somebody, the fading, coming back, and how long it is still the same chase.
    const float Patience = 5f, Goes = 2.5f, Comes = 0.4f, SameChase = 9f;
    // Far away it is duller and softer. Closer goes per second.
    const float FarTone = 1100f, OpenTone = 22000f, FarLoud = 0.5f, Closer = 0.4f;
    // So much louder than this it is alone, without the four layers.
    const float Alone = 0.3f;

    public static readonly string[] Sounds = pieces.Concat(pieces.Select(End)).ToArray();

    AudioSource[] loops, ends;
    AudioLowPassFilter tone;
    int now = -1, last = -1;
    float loud, near, lost, endLoud;
    bool hasEnded;

    // You hear a heart in it.
    public bool HasHeart => now == 0 && loud > 0f;

    static string End(string piece) => piece + " end";

    void Awake()
    {
        Mixer.Here.Prepare(Sounds);
        loops = Array.ConvertAll(pieces, piece => Mixer.Here.Flat(piece, gameObject));
        ends = Array.ConvertAll(pieces, piece => Mixer.Here.Flat(End(piece), Mixer.Here.gameObject));
        foreach (AudioSource end in ends) end.loop = false;
        tone = gameObject.AddComponent<AudioLowPassFilter>();
    }

    // Size is 0 while he runs after nobody here. Close from 0 to 1, looks as in Night.
    public void Follow(float size, float close, float looks)
    {
        float delta = Time.deltaTime;
        if (size > 0f) Run(size, looks);
        else if (now >= 0) Lose(delta);
        if (now < 0 && endLoud == 0f) return;

        float wanted = size > 0f ? size : lost < Patience ? loud : 0f;
        loud = Mathf.MoveTowards(loud, wanted, delta / (wanted > loud ? Comes : Goes));
        near = Mathf.MoveTowards(near, close, delta * Closer);
        if (size > 0f) endLoud = Mathf.MoveTowards(endLoud, 0f, delta / Comes);
        tone.cutoffFrequency = OpenTone * Mathf.Pow(FarTone / OpenTone, 1f - near);
        if (now >= 0) loops[now].volume = loud * Mathf.Lerp(FarLoud, 1f, near) * Mixer.Here.MusicRoom;
        ends[last].volume = endLoud * Mixer.Here.MusicRoom;
        if (!ends[last].isPlaying) endLoud = 0f;
        Mixer.Here.Chase = Mathf.Clamp01(loud / Alone);
    }

    // It is over, or whoever plays here watches somebody else now: it sinks without waiting.
    public void End() => lost = Mathf.Max(lost, Patience);

    // He has somebody: nothing may sound into the silence of the scare.
    public void Cut()
    {
        if (last < 0) return;
        loops[last].Stop();
        ends[last].Stop();
        (now, loud, endLoud, Mixer.Here.Chase) = (-1, 0f, 0f, 0f);
    }

    void Run(float size, float looks)
    {
        (lost, hasEnded) = (0f, false);
        if (now >= 0) return;
        if (last >= 0) ends[last].Stop();
        now = last = Next(looks, last);
        // The blow is open and whole, wherever he comes from.
        (loud, near, endLoud) = (size, 1f, 0f);
        loops[now].Play();
    }

    void Lose(float delta)
    {
        lost += delta;
        if (lost > Patience && !hasEnded)
        {
            (hasEnded, endLoud) = (true, loud);
            ends[now].Play();
        }
        if (lost < SameChase) return;
        loops[now].Stop();
        now = -1;
    }

    // The later, the wilder, and never the same twice in a row.
    static int Next(float looks, int before)
    {
        if (looks >= 1f && before != Whole) return Whole;
        (int from, int until) = looks >= 1f ? (3, 5) : looks >= HourRules.Half ? (2, 4) : looks >= DemonHalf.Faults ? (1, 4) : (0, 3);
        bool isAmong = before >= from && before < until;
        int next = Random.Range(from, isAmong ? until - 1 : until);
        return isAmong && next >= before ? next + 1 : next;
    }
}
