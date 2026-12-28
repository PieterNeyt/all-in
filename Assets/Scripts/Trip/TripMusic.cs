using System;
using UnityEngine;

// The music of the trip of whoever plays here (TripTune), instead of that of the castle. All layers go round together, only how loud they are changes.
// Next to Tripping, and after it.
[DefaultExecutionOrder(61)]
public class TripMusic : MonoBehaviour
{
    // Seconds: when a trip breaks off, and until the castle is heard again after that. How far it may be beside the clock of the trip.
    const float Breaks = 0.5f, Back = 2f, Off = 0.25f;

    public Tripping Trip;

    AudioSource[][] pieces;
    float[] begins;
    // What was heard last, for when it breaks off.
    readonly float[] shares = new float[TripTune.Layers];
    float left;
    double starts;
    TripKind kind;
    bool wasOn;

    void Start() => pieces = Array.ConvertAll(TripTune.Names, names => Array.ConvertAll(names, name => Mixer.Here.Flat(name, gameObject)));

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (Trip.IsOn && !wasOn) Begin();
        wasOn = Trip.IsOn;
        if (Trip.IsOn) Follow();
        else
        {
            left = Mathf.MoveTowards(left, 0f, delta / Breaks);
            Mixer.Here.ForTrip = Mathf.MoveTowards(Mixer.Here.ForTrip, 0f, delta / Back);
        }
        float room = left * Mixer.Here.TuneRoom * Mathf.Lerp(1f, TripSounds.UnderHim, Mixer.Here.Fear) * (Trip.IsCalm ? TripSounds.Calm : 1f);
        for (int i = 0; i < TripTune.Layers; i++)
        {
            AudioSource layer = pieces[(int)kind][i];
            layer.volume = shares[i] * room;
            if (left == 0f && layer.isPlaying) layer.Stop();
        }
    }

    void Begin()
    {
        foreach (AudioSource layer in pieces[(int)kind]) layer.Stop();
        (kind, left, starts) = (Trip.Kind, 1f, double.NegativeInfinity);
        begins = Array.ConvertAll(Trip.Parts, part => part.From);
        Mixer.Here.Prepare(TripTune.Names[(int)kind]);
    }

    void Follow()
    {
        float at = Trip.Seconds, pitch = TripTune.Pitch(kind, at);
        // The heart of TripSounds beats along, so both have to keep the same time.
        double wanted = AudioSettings.dspTime - (at - TripRules.Quiet);
        if (Math.Abs(wanted - starts) > Off) Play(starts = wanted);
        for (int i = 0; i < TripTune.Layers; i++)
        {
            shares[i] = TripTune.Loud(i, at, begins, Trip.HasFinale);
            pieces[(int)kind][i].pitch = pitch;
        }
        Mixer.Here.ForTrip = 1f - TripTune.Castle(at, Trip.Ending, Trip.HasFinale);
    }

    void Play(double from)
    {
        double soon = Math.Max(from, AudioSettings.dspTime + 0.1);
        foreach (AudioSource layer in pieces[(int)kind])
        {
            layer.Stop();
            layer.timeSamples = (int)((soon - from) % TripTune.Loop * layer.clip.frequency) % layer.clip.samples;
            layer.PlayScheduled(soon);
        }
    }

    void OnDestroy()
    {
        if (Mixer.Here != null) Mixer.Here.ForTrip = 0f;
    }
}
