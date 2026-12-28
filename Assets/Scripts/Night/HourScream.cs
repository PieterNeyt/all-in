using UnityEngine;

// He screams at every full hour. Everybody hears it everywhere, out of the doorway that leads to him, a moment after the stroke of the clock. After the Mixer has looked for sounds with a place: this one is not held back by walls.
[DefaultExecutionOrder(41)]
public class HourScream : MonoBehaviour
{
    // In seconds: how long the clock may ring by itself.
    const float AfterStroke = 1.1f;
    // It has a side, and is all around you.
    const float Sided = 0.8f;
    // With Jump scares on Fewer.
    const float Calm = 0.4f;

    // One for every hour, from eight to twelve.
    public AudioClip[] Clips;

    readonly HourCries cries = new HourCries();
    AudioSource voice;
    int from = -1;

    void Start()
    {
        voice = new GameObject("Scream of the hour").AddComponent<AudioSource>();
        voice.transform.SetParent(transform, false);
        (voice.playOnAwake, voice.dopplerLevel, voice.spatialBlend, voice.spread, voice.priority) = (false, 0f, Sided, 40f, 0);
        // How loud it is only HourRules says.
        (voice.minDistance, voice.maxDistance) = (900f, 1000f);
    }

    void LateUpdate()
    {
        NightState night = Night.Now.State;
        bool isRunning = night.Phase is NightPhase.Out or NightPhase.Demon;
        int hour = cries.Step(Time.deltaTime, night.Left, isRunning, night.Phase == NightPhase.Demon && !night.IsDue && !Night.Now.IsTurning);
        if (hour > 0) Scream(hour);
        // Another room has another doorway to him.
        else if (voice.isPlaying && House.Now.Here != from) Aim();
    }

    void Scream(int hour)
    {
        DemonLook him = Hunter.Now.Look;
        // Whoever he has by the face hears him already.
        if (Shop.Now.IsHere) Shop.Now.Gerald.Scared();
        if (him.IsScaring) return;
        float after = hour < HourRules.Hours ? AfterStroke : 0f;
        voice.clip = Clips[hour - 1];
        voice.volume = HourRules.Loud(hour, Aim()) * (Settings.JumpScares.IsOn ? 1f : Calm);
        voice.PlayDelayed(after);
        him.Cry(after, voice.clip.length * 0.7f);
    }

    // Gives the metres to him.
    float Aim()
    {
        from = House.Now.Here;
        // Where no way leads to him it has no side.
        voice.transform.position = House.Now.Hear(Hunter.Now.State.At, out Vector3 place, out float length, out _) ? place : Crew.Now.View.transform.position;
        return length;
    }
}
