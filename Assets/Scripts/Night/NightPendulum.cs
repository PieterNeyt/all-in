using UnityEngine;

// The clock of the clock room at night. It stands still and says nothing as long as the demon is in the room or right behind one of its doors.
public class NightPendulum : MonoBehaviour
{
    const float Swing = 22f, WheelJump = 6f, Dies = 2f, Quiet = 0.5f;

    public Room Room;
    public Transform Pendulum;
    public Transform[] Wheels;
    public Quaternion[] Starts;
    public float[] Ratios;
    // How far the great wheel jumps with every beat.
    public float TurnPerBeat;

    float shown, wide = 1f;

    static bool IsNear(HunterState demon)
    {
        if (demon.Mood == HunterMood.Away) return false;
        if (demon.At.Room == NightRing.Clock) return true;
        for (int port = 0; port < NightRing.Ports(NightRing.Clock); port++) if (House.Now.Behind(NightRing.Clock, port, out _) == demon.At.Room) return true;
        return false;
    }

    void Update()
    {
        bool isStill = IsNear(Hunter.Now.State), isHere = House.Now.Here == NightRing.Clock;
        if (isHere && isStill && Hunter.Now.State.Mood != HunterMood.Hunts) Mixer.Here.Hold(Quiet);
        if (!Room.IsShown) return;
        float swing = Mathf.Repeat(Time.time, ClockRules.Loop), turned = (int)(swing / ClockRules.Period * 2f) * TurnPerBeat;
        wide = Mathf.MoveTowards(wide, isStill ? 0f : 1f, Dies * Time.deltaTime);
        Pendulum.localRotation = Quaternion.Euler(0f, 0f, wide * Swing * Mathf.Sin(swing / ClockRules.Period * 2f * Mathf.PI));
        if (isStill) return;
        // A new round of the sound begins at nothing.
        shown = turned < shown ? turned : Mathf.MoveTowards(shown, turned, TurnPerBeat * WheelJump * Time.deltaTime);
        for (int i = 0; i < Wheels.Length; i++) Wheels[i].localRotation = Starts[i] * Quaternion.Euler(0f, 0f, shown * Ratios[i]);
        if (isHere) Mixer.Here.FollowAir("Room clock", swing);
    }
}
