using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Your own heart and breath when he is near. Only on the computer of whoever is afraid, and nothing of it is on the line. Tension adds it. After Hunter.
[DefaultExecutionOrder(46)]
public class HeartAndBreath : MonoBehaviour
{
    // In metres on foot, so a wall makes him further away: from where the heart is heard and where it is at its worst.
    // From where is another distance every time that he comes, and now and then it notices him late: a quiet heart proves nothing.
    const float FromLeast = 7f, FromMost = 14f, FromLate = 5f, Late = 0.2f, Worst = 2.5f, Gone = 16f;
    // Beats a minute and how loud, far away and close by.
    const float Slow = 64f, Fast = 148f, Soft = 0.16f, Loud = 0.75f;
    // The breath begins a little nearer than the heart. In a hiding place you hold it.
    const float BreathFrom = 0.25f, InHiding = 0.3f, PaceSlow = 0.85f, PaceFast = 1.2f, PaceInHiding = 0.72f;
    const float Looks = 0.2f, Rises = 0.8f, Sinks = 0.25f;
    // The edge of the picture and the gamepad, with every beat. The rooms have an edge of 0.4 of their own.
    const float Edge = 0.66f, EdgeMost = 0.5f, Fades = 6f, Trembles = 0.35f, TremblesFor = 0.09f;

    public ChaseMusic Music;

    AudioSource heart;
    Volume edge;
    VolumeProfile profile;
    Gamepad pad;
    float comes = FromMost, wanted, near, untilLook, untilBeat, inBeat, since = 9f;

    // How near he is, from 0 to 1, and how many times the heart has beaten. For whoever tests it.
    public float Near => near;
    public int Beats { get; private set; }

    void Start()
    {
        Mixer.Here.Prepare(new[] { "Heartbeat" });
        heart = Mixer.Here.Flat("Heartbeat", gameObject);
        heart.loop = false;
        edge = gameObject.AddComponent<Volume>();
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        (edge.isGlobal, edge.priority, edge.weight, edge.sharedProfile) = (true, 40f, 0f, profile);
        var ring = profile.Add<Vignette>();
        ring.intensity.Override(Edge);
        ring.color.Override(new Color(0.09f, 0f, 0f));
    }

    void OnDisable() => Still();
    void OnDestroy() => Destroy(profile);

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if ((untilLook -= delta) <= 0f) (untilLook, wanted) = (Looks, Nearness());
        near = Mathf.MoveTowards(near, wanted, delta * (wanted > near ? Rises : Sinks));
        since += delta;
        float body = Settings.BodyLoudness * Mixer.Here.UnderTalk;
        bool isHidden = Hunter.Now.IsHidden(Crew.Now.Me);
        Mixer.Here.Breath = (Mathf.InverseLerp(BreathFrom, 1f, near) * (isHidden ? InHiding : 1f) * body, isHidden ? PaceInHiding : Mathf.Lerp(PaceSlow, PaceFast, near));
        if (IsTime(delta) && near > 0f) Beat(body);
        edge.weight = EdgeMost * near * Mathf.Exp(-since * Fades);
        if (since > TremblesFor) Still();
    }

    // On the last day on the beat of the music, so that there is only one heart.
    bool IsTime(float delta)
    {
        if (LastDay.Now.IsUnderway)
        {
            float before = inBeat;
            inBeat = LastDayMusic.Now.InBeat;
            return inBeat < before;
        }
        untilBeat = near > 0f ? untilBeat - delta : 0f;
        return untilBeat <= 0f;
    }

    void Beat(float body)
    {
        untilBeat = 60f / Mathf.Lerp(Slow, Fast, near);
        // That music has a heart of its own.
        if (Music.HasHeart) return;
        (since, heart.volume, heart.pitch) = (0f, Mathf.Lerp(Soft, Loud, near) * body, Mathf.Lerp(0.92f, 1.1f, near));
        heart.Play();
        Beats++;
        if (!Keys.IsPad || Gamepad.current == null) return;
        pad = Gamepad.current;
        pad.SetMotorSpeeds(Trembles * near, 0f);
    }

    void Still()
    {
        pad?.ResetHaptics();
        pad = null;
    }

    // 0 where he cannot come or already has you.
    float Nearness()
    {
        int me = Crew.Now.Me;
        if (!Hunter.Now.IsAbout || !Crew.Now.IsIn || !Night.Now.IsLoose(me) || Hunter.Now.Drags(me) || !LordHunt.IsOn && Crew.Now.At(me).Room == Night.Now.Bedroom) return 0f;
        RoomSpot him = Hunter.Now.Where;
        if (!House.Now.Hear(him, out Vector3 from, out float length, out _)) return 0f;
        float far = length + Vector3.Distance(from, Crew.Now.View.transform.position);
        if (far > Gone) comes = Random.value < Late ? FromLate : Random.Range(FromLeast, FromMost);
        return Mathf.InverseLerp(Hunter.Now.State.Chased == me ? FromMost : comes, Worst, far);
    }
}
