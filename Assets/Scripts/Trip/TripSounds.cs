using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What whoever trips hears besides the voices: soft, by the seconds of every act. In both ears and at no place, so that what does have a place is real.
// Next to Tripping, and after it.
[DefaultExecutionOrder(61)]
public class TripSounds : MonoBehaviour
{
    // Until 0 is one sound, otherwise it goes round until then. Pitch slides to PitchTo. Side is from -1 to 1.
    readonly struct Cue
    {
        public readonly float At, Until, Loud, Pitch, PitchTo, Side;
        public readonly string Name;

        public Cue(float at, string name, float loud, float pitch = 1f, float side = 0f) => (At, Until, Name, Loud, Pitch, PitchTo, Side) = (at, 0f, name, loud, pitch, pitch, side);
        public Cue(float at, float until, string name, float loud, float pitch, float pitchTo) => (At, Until, Name, Loud, Pitch, PitchTo, Side) = (at, until, name, loud, pitch, pitchTo, 0f);
    }

    class Playing
    {
        public AudioSource Source;
        public Cue Cue;
        public float Since, Lasts, Ends;
    }

    // The heart is the measure of the green music; the other two have a measure of their own.
    const float Pulse = 1f / TripTune.GreenBeat;
    // By the name of the act: the seconds it was timed for (a longer one goes slower), heartbeats a second, and its sounds.
    static readonly (string act, float length, float heart, Cue[] cues)[] Acts =
    {
        ("FingerAct", 8f, Pulse, new[] { new Cue(0f, 8f, "Trip room", 0.5f, 1f, 0.94f), new Cue(1.2f, "Trip rubber", 0.3f, 0.7f, -0.4f), new Cue(2.6f, "Trip rubber", 0.35f, 0.62f, 0.4f), new Cue(5.6f, "Trip swallow", 0.35f, 0.9f) }),
        ("MeltAct", 14f, Pulse, new[]
        {
            new Cue(0f, 14f, "Trip room", 0.65f, 0.94f, 0.8f), new Cue(3.3f, "Trip swallow", 0.35f, 0.75f, 0.5f), new Cue(6.5f, "Trip rubber", 0.3f, 0.5f, -0.5f), new Cue(9.2f, "Trip swallow", 0.45f, 0.65f, -0.3f), new Cue(12.3f, "Trip rubber", 0.35f, 0.45f, 0.4f)
        }),
        ("ThroatAct", 11f, Pulse, new[]
        {
            new Cue(0f, 11f, "Trip room", 0.5f, 0.8f, 0.72f), new Cue(1f, 9.5f, "Trip giant breathes", 0.45f, 1.25f, 1.1f), new Cue(2.9f, "Trip swallow", 0.4f, 0.8f), new Cue(5.2f, "Trip swallow", 0.8f, 0.7f), new Cue(7.7f, "Trip swallow", 1f, 0.55f), new Cue(8.6f, "Trip swallow", 0.7f, 0.8f)
        }),
        ("BalloonAct", 11f, 0f, new[]
        {
            new Cue(0f, 11f, "Trip room", 0.45f, 0.86f, 0.98f), new Cue(0.5f, "Trip rubber", 0.4f, 0.8f), new Cue(1.5f, "Trip rubber", 0.45f, 0.95f, -0.4f), new Cue(2.5f, "Trip rubber", 0.5f, 1.1f, 0.4f), new Cue(3.4f, "Trip rubber", 0.35f, 1.3f),
            new Cue(6.7f, "Trip rubber", 0.6f, 1.4f), new Cue(7.7f, "Trip pop", 0.8f), new Cue(8f, 10.6f, "Trip tiny voices", 0.5f, 1.1f, 1f)
        }),
        ("PaperAct", 11f, 0f, new[]
        {
            new Cue(0f, 11f, "Trip room", 0.45f, 0.82f, 0.9f), new Cue(0.75f, "Trip folds", 0.6f), new Cue(2.9f, "Trip folds", 0.6f, 0.92f, -0.3f), new Cue(3.6f, "Trip folds", 0.6f, 1.08f, 0.3f), new Cue(4.3f, "Trip folds", 0.55f, 1.2f), new Cue(8.4f, "Trip folds", 0.35f, 0.8f), new Cue(10.3f, "Trip folds", 0.6f, 0.9f)
        }),
        ("AllFacesAct", 11f, 0f, new[] { new Cue(0f, 11f, "Trip room", 0.55f, 0.84f, 0.74f), new Cue(3.1f, 8.1f, "Trip tiny voices", 0.35f, 0.55f, 0.7f), new Cue(8.3f, "Trip swallow", 0.4f, 0.7f) }),
        ("FoldAct", 12f, 0f, new[] { new Cue(0f, 12f, "Trip room", 0.55f, 0.9f, 0.68f), new Cue(1.3f, "Trip huge wood", 0.45f, 0.9f), new Cue(11.3f, "Trip folds", 0.5f, 0.5f) }),
        // They all stop at once, and then it is still.
        ("TinyAct", 7f, 0f, new[] { new Cue(0f, 4f, "Trip room", 0.45f, 0.72f, 0.66f), new Cue(0f, 3.8f, "Trip tiny feet", 0.8f, 0.95f, 1.12f), new Cue(0.2f, 3.8f, "Trip tiny voices", 0.7f, 0.95f, 1.15f) }),
        // First nothing at all. What has a side there is played by TripFinale.
        ("TripFinale", TripRules.FinaleLong, 0f, new[] { new Cue(6.4f, 28f, "Trip giant breathes", 0.7f, 1f, 0.92f), new Cue(28.5f, "Trip falls", 0.8f) }),
        // The heart slows down, and there is nothing else left to hear.
        ("LandAct", TripRules.LandingLong, 0.8f, new[] { new Cue(0f, 3.6f, "Trip room", 0.35f, 0.7f, 0.95f), new Cue(1.3f, "Trip swallow", 0.45f, 0.7f) }),
        ("ZipperAct", 10.5f, 0f, new[] { new Cue(4.6f, "Trip zipper", 0.75f, 1.1f), new Cue(5.85f, "Turn stretch", 0.5f, 0.9f, -0.3f), new Cue(6.25f, "Turn ribs", 0.6f, 1f, 0.3f), new Cue(6.6f, "Turn stretch", 0.6f, 0.75f), new Cue(6.8f, "Turn spine", 0.6f, 1.05f, -0.2f) })
    };
    const float HeartLoud = 0.5f;
    // Seconds that a loop comes and goes, and how much too late a sound is left out.
    const float Fades = 0.9f, TooLate = 0.4f;
    // What is left while a friend talks, when the demon is near, and for whoever wants it calm.
    const float UnderFriend = 0.45f;
    public const float UnderHim = 0.3f, Calm = 0.6f;

    // Every sound of a trip: those of the table, what the acts play themselves, and the finale. Unpacked while nothing happens yet.
    public static readonly string[] Names = Acts.SelectMany(a => a.cues).Select(c => c.Name).Concat(new[]
    {
        "Trip heart", "Bone cracks", "Planks crack", "Castle moves", "Step stone", "Body dragged", "Shoe pat", "Far laugh", "Retches", "Turn tear", "Turn scream", "Wet slap",
        "Dust trickle", "Slab sinks", "Creak", "Old floor creaks", "Gate groans", "Breath behind", "Turn twitch", "Host hums", "Rope creaks", "Cloth slides", "Mask creaks", "Whisper beside", "Great bang", "Breath scared", "Corridor draught",
    }).Distinct().ToArray();

    public static TripSounds Now { get; private set; }

    public Tripping Trip;

    readonly List<Playing> playing = new List<Playing>();
    TripAct act;
    bool isReady;
    Cue[] cues;
    int next, beats;
    float before, under = 1f, timed, heart;

    void Awake() => Now = this;

    void OnDestroy()
    {
        Hush();
        if (Now == this) Now = null;
    }

    // For an act that knows the moment better than the table.
    public void Play(string name, float loud, float pitch = 1f, float side = 0f) => Begin(new Cue(0f, name, loud, pitch, side), 0f);

    void LateUpdate()
    {
        if (!Trip.IsOn)
        {
            if (playing.Count > 0) Hush();
            (act, isReady) = (null, false);
            return;
        }
        if (!isReady) Mixer.Here.Prepare(Names);
        isReady = true;
        Tripping.Part now = default;
        foreach (Tripping.Part part in Trip.Parts) if (Trip.Seconds >= part.From && Trip.Seconds < part.From + part.Length) now = part;
        float at = Trip.Seconds - now.From;
        if (now.Act != act || at < before) Enter(now);
        before = at;
        if (act != null) Follow(at * timed / now.Length, now.Length / timed);
        Mix(Time.deltaTime);
    }

    void Enter(Tripping.Part part)
    {
        (act, next) = (part.Act, 0);
        foreach (Playing one in playing) if (one.Source.loop) one.Ends = Mathf.Min(one.Ends, one.Since);
        if (act == null) return;
        string name = act.GetType().Name;
        int which = Array.FindIndex(Acts, a => a.act == name);
        if (which < 0) throw new ArgumentException($"There are no sounds for {name}.");
        (_, timed, heart, cues) = Acts[which];
        // One that falls exactly on the first moment counts.
        beats = heart == 0f ? 0 : Mathf.CeilToInt((part.From - TripRules.Quiet) * heart) - 1;
    }

    // Slower: how many real seconds one of the table lasts.
    void Follow(float t, float slower)
    {
        for (; next < cues.Length && cues[next].At <= t; next++)
        {
            Cue cue = cues[next];
            if (t - cue.At < TooLate || t < cue.Until) Begin(cue, (cue.Until - Mathf.Max(cue.At, t)) * slower);
        }
        float beat = (Trip.Seconds - TripRules.Quiet) * heart;
        int due = Mathf.FloorToInt(beat);
        if (due > beats && beat - due < 0.5f) Play("Trip heart", HeartLoud);
        beats = due;
    }

    void Begin(Cue cue, float lasts)
    {
        AudioSource source = Mixer.Here.Flat(cue.Name);
        (source.loop, source.pitch, source.panStereo) = (cue.Until > 0f, cue.Pitch, cue.Side);
        playing.Add(new Playing { Source = source, Cue = cue, Lasts = lasts, Ends = lasts });
        source.volume = cue.Until > 0f ? 0f : Loud(cue);
        source.Play();
    }

    float Loud(Cue cue) => cue.Loud * under * (Trip.IsCalm ? Calm : 1f);

    void Mix(float delta)
    {
        float wanted = Mathf.Min(Voice.IsFriendTalking ? UnderFriend : 1f, Mathf.Lerp(1f, UnderHim, Mixer.Here.Fear));
        under = Mathf.MoveTowards(under, wanted, delta * (wanted < under ? 4f : 0.8f));
        for (int i = playing.Count - 1; i >= 0; i--)
        {
            Playing one = playing[i];
            one.Since += delta;
            bool isLoop = one.Source.loop;
            float share = isLoop ? Mathf.Clamp01(one.Since / Fades) * Mathf.Clamp01(1f - (one.Since - one.Ends) / Fades) : 1f;
            one.Source.volume = Loud(one.Cue) * share;
            if (isLoop) one.Source.pitch = Mathf.Lerp(one.Cue.Pitch, one.Cue.PitchTo, one.Since / one.Lasts);
            if (isLoop ? one.Since < one.Ends + Fades : one.Source.isPlaying) continue;
            Destroy(one.Source);
            playing.RemoveAt(i);
        }
    }

    void Hush()
    {
        foreach (Playing one in playing) if (one.Source != null) Destroy(one.Source);
        playing.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
