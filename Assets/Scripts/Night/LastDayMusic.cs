using System;
using UnityEngine;

// Plays the music of the last day (LastDayScore) instead of that of the castle.
// After the Mixer, which says what the moment leaves of it.
[DefaultExecutionOrder(51)]
public class LastDayMusic : MonoBehaviour
{
    // Seconds in which the music of the castle goes and comes.
    const float Changes = 2.5f;

    public static LastDayMusic Now { get; private set; }

    // How close he is to whoever hears this, from 0 to 1. Tension says it.
    [NonSerialized] public float Near;
    // What a film leaves of it: it holds its breath before a blow.
    [NonSerialized] public float Left = 1f;

    readonly LastDayScore score = new LastDayScore(LordTurning.Bursts);
    AudioSource[][] pieces;
    AudioSource hit;

    AudioSource[] Playing => pieces[(int)score.Phase];
    // For whoever wants to walk or beat along: seconds of a beat now, and how far in it the music is, from 0 to 1.
    public float Beat => LastDayTune.Beats[(int)score.Phase] / score.Pitch;
    public float InBeat => score.Phase == EndPhase.None ? 0f : Playing[0].time / LastDayTune.Beats[(int)score.Phase] % 1f;

    void Awake() => Now = this;

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    void Start()
    {
        foreach (string[] names in LastDayTune.Names) Mixer.Here.Prepare(names);
        Mixer.Here.Prepare(new[] { LastDayTune.Hit });
        pieces = Array.ConvertAll(LastDayTune.Names, names => Array.ConvertAll(names, name => Mixer.Here.Flat(name, gameObject)));
        hit = Mixer.Here.Flat(LastDayTune.Hit, gameObject);
        hit.loop = false;
        Tune.Text("Last day/Music", () => $"{score.Phase}, {60f / Mathf.Max(Beat, 0.01f):0} to the minute", this);
    }

    void LateUpdate()
    {
        LastDay day = LastDay.Now;
        Mixer.Here.ForLastDay = Mathf.MoveTowards(Mixer.Here.ForLastDay, day.IsUnderway ? 1f : 0f, Time.deltaTime / Changes);
        double now = AudioSettings.dspTime;
        bool wasWaiting = now < score.Starts;
        AudioSource[] before = Playing;
        if (score.Step(now, Time.deltaTime, day.State.Stage, day.Since, Mathf.InverseLerp(0f, day.Road.Count - 1, day.State.Passed), Near, IsLast())) Set(wasWaiting ? before : null);
        for (int p = 1; p < pieces.Length; p++)
            for (int i = 0; i < pieces[p].Length; i++)
            {
                AudioSource layer = pieces[p][i];
                bool isNow = p == (int)score.Phase;
                layer.volume = score.Loud((EndPhase)p, i) * Mixer.Here.TuneRoom * Left;
                if (isNow) layer.pitch = score.Pitch;
                else if (layer.volume == 0f && score.Loud((EndPhase)p, 0) == 0f && layer.isPlaying) layer.Stop();
            }
        hit.volume = score.Loud(EndPhase.Broken, 0) * Mixer.Here.TuneRoom * Left;
    }

    // Late is what still waited for its bar, and now never begins.
    void Set(AudioSource[] late)
    {
        if (late != null) foreach (AudioSource layer in late) layer.Stop();
        foreach (AudioSource layer in Playing)
        {
            layer.Stop();
            (layer.timeSamples, layer.pitch) = (0, 1f);
            layer.PlayScheduled(score.Starts);
        }
        if (score.Phase == EndPhase.Broken) hit.PlayScheduled(score.Starts);
    }

    static bool IsLast()
    {
        BombRun bomb = BombRun.Now;
        return bomb.IsBurning || bomb.State.Where == BombWhere.Carried && bomb.At.Room == NightRing.Hall && Vector3.Distance(bomb.At.At, GreatDoor.Now.Inside.At) < LastDayTune.LastMetres;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
