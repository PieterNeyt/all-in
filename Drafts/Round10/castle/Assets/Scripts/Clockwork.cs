using UnityEngine;

// The clock room by itself: the pendulum swings, the wheels jump with every beat, and the hands show the hour of the evening.
[DefaultExecutionOrder(-25)]
public class Clockwork : MonoBehaviour
{
    const float Swings = 22f, Bob = 0.9f, Thick = 0.2f, Knock = 5.5f, HitPause = 1.2f, WheelJump = 6f;

    public Room Room;
    public Transform Pendulum, HourHand, MinuteHand;
    public Transform[] Wheels;
    public float[] Turns, Phases, Ratios;
    // How far a wheel jumps with every beat, and how far below its joint the bob hangs.
    public float TurnPerBeat, BobLow;

    Moving castle;
    float shown, sinceHit = HitPause;

    void Start() => castle = FindAnyObjectByType<Moving>();

    void Update()
    {
        if (!Room.IsShown) return;
        float swing = Mathf.Repeat(Time.time, ClockRules.Loop), turned = (int)(swing / ClockRules.Period * 2f) * TurnPerBeat;
        Pendulum.localRotation = Quaternion.Euler(0f, 0f, Swings * Mathf.Sin(swing / ClockRules.Period * 2f * Mathf.PI));
        // A new round of the sound begins at nothing.
        shown = turned < shown ? turned : Mathf.MoveTowards(shown, turned, TurnPerBeat * WheelJump * Time.deltaTime);
        for (int i = 0; i < Wheels.Length; i++) Wheels[i].localRotation = Quaternion.Euler(0f, Turns[i], 0f) * Quaternion.Euler(0f, 0f, Phases[i] + shown * Ratios[i]);
        float minutes = (castle.State.Clock - Ring.Midnight) * 60f;
        HourHand.localRotation = Quaternion.Euler(0f, 0f, 0.5f * minutes);
        MinuteHand.localRotation = Quaternion.Euler(0f, 0f, 6f * minutes);
        if (castle.Here != Room) return;
        Mixer.Here.FollowAir("Room clock", swing);
        sinceHit += Time.deltaTime;
        if (sinceHit > HitPause) Meet(NetStage.Now.Me, swing);
    }

    // It gives whoever stands in its way a push. Each computer looks after its own player.
    void Meet(Player who, float swing)
    {
        Vector3 bob = Room.transform.InverseTransformPoint(Pendulum.TransformPoint(Vector3.down * BobLow)), me = Room.transform.InverseTransformPoint(who.transform.position);
        float chest = Mathf.Clamp(bob.y, me.y + 0.2f, me.y + who.Physique.Tall - 0.2f), reach = Bob + who.Physique.Radius, aside = me.x - bob.x, high = chest - bob.y, ahead = me.z - bob.z;
        if (aside * aside + high * high > reach * reach || Mathf.Abs(ahead) > Thick + who.Physique.Radius) return;
        sinceHit = 0f;
        float way = Mathf.Sign(Mathf.Cos(swing / ClockRules.Period * 2f * Mathf.PI));
        who.Nudge(Room.transform.TransformDirection(new Vector3(way * 0.6f, 0f, ahead >= 0f ? 1f : -1f).normalized * Knock));
        who.Stumble();
        Mixer.Here.Play("Door bangs", who.Eye.position, 0.9f).pitch = 0.7f;
    }
}
