using UnityEngine;

// The clock of the clock room at night. It stands still and says nothing as long as the demon is in the room or right behind one of its doors.
public class NightPendulum : MonoBehaviour
{
    const float Swing = 22f, WheelJump = 6f, Dies = 2f, Quiet = 0.5f, Finds = 5f;

    public Room Room;
    public Transform Pendulum;
    public Transform[] Wheels;
    public Quaternion[] Starts;
    public float[] Ratios;
    // How far the great wheel jumps with every beat.
    public float TurnPerBeat;

    // Somebody has hold of it: the angle he has it at. Null and it swings on, back to the beat.
    [System.NonSerialized] public float? Held;
    // In degrees, and per second.
    public float Angle { get; private set; }
    public float Speed { get; private set; }

    float shown, off, wide = 1f;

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
        float swing = Mathf.Repeat(Time.time, ClockRules.Loop), turned = (int)(swing / ClockRules.Period * 2f) * TurnPerBeat;
        wide = Mathf.MoveTowards(wide, isStill ? 0f : 1f, Dies * Time.deltaTime);
        float own = wide * Swing * Mathf.Sin(swing / ClockRules.Period * 2f * Mathf.PI), before = Angle;
        off = Held is float held ? held - own : Mathf.MoveTowards(off, 0f, Finds * Time.deltaTime);
        Angle = own + off;
        if (Time.deltaTime > 0f) Speed = (Angle - before) / Time.deltaTime;
        if (!Room.IsShown) return;
        Pendulum.localRotation = Quaternion.Euler(0f, 0f, Angle);
        if (isStill || Held != null) return;
        // A new round of the sound begins at nothing.
        shown = turned < shown ? turned : Mathf.MoveTowards(shown, turned, TurnPerBeat * WheelJump * Time.deltaTime);
        for (int i = 0; i < Wheels.Length; i++) Wheels[i].localRotation = Starts[i] * Quaternion.Euler(0f, 0f, shown * Ratios[i]);
        if (isHere) Mixer.Here.FollowAir("Room clock", swing);
    }
}
