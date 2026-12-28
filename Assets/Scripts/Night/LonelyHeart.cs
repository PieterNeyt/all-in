using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LonelyHeartState
{
    public int Night;
    // Only goes up. Who rang last, and whether it answered.
    public int Rings, Ringer;
    public bool HasAnswered, IsWeak;
    // The room of whoever rang and the door he must take there, or -1 when the heart is in that same room. Jar is where it beats, Far how many metres it is to walk.
    public int Room, Port;
    public RoomSpot Jar;
    public float Far;
}

[Serializable]
public struct LonelyHeartAsk
{
    public int None;
}

// A heart in a jar that is put in a room, and a bell that is kept. Ring, and it beats three times at the door that leads to it, for everybody to hear, and he hears it in its own room.
// The jar is a thing of Bags: its Extra counts the nights since it was put down outside the bedroom, 1 fresh, 2 weak, 3 dead.
[DefaultExecutionOrder(29)]
public class LonelyHeart : Post<LonelyHeartState, LonelyHeartAsk>
{
    public const int Dead = 3;
    public const float Again = 5f, Carries = 16f;
    // Seconds before the first beat, and between two of them when it is near and when it is Furthest metres away.
    const float First = 0.55f, Fast = 0.32f, Slow = 1.15f, Furthest = 70f, Fades = 0.3f, Bright = 9f, DoorHigh = 1.5f, Weakly = 0.6f;
    const int Beats = 3;

    public static LonelyHeart Now { get; private set; }

    readonly float[] ready = new float[Crew.Most];
    Light red;
    int rings, beats;
    float since = float.PositiveInfinity, beat;

    protected override string Line => "lonely heart";

    // Null without one that lives.
    static BagThing Jar => Bags.Now.State.Things.Find(t => t.What == Good.LonelyHeart && t.Extra < Dead);
    static RoomSpot At(BagThing jar) => jar.IsCarried ? Crew.Now.At(jar.Body) : jar.At;

    // One at a time.
    public bool Lives => Jar != null;
    // Where it was put and still lives: that room has to stay in the castle. -1 for none.
    public int Room => Jar is BagThing jar && !jar.IsCarried && jar.Extra > 0 ? jar.At.Room : -1;

    void Awake()
    {
        Now = this;
        red = new GameObject("Red door").AddComponent<Light>();
        red.transform.SetParent(transform, false);
        (red.type, red.range, red.color, red.shadows, red.enabled) = (LightType.Point, 5f, new Color(1f, 0.05f, 0.03f), LightShadows.None, false);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- Where it is decided

    // With every heart comes a bell, and the one of the last heart is gone.
    public void Sold(int body, RoomSpot plank)
    {
        foreach (BagThing old in Bags.Now.State.Things.FindAll(t => t.What == Good.Bell)) Bags.Now.Remove(old);
        if (!Bags.Now.Give(body, Good.Bell)) Bags.Now.Lay(Good.Bell, plank);
    }

    protected override void Judge(LonelyHeartAsk ask, int body)
    {
        if (!Tools.CanUse(body) || Bags.Now.Held(body) != Good.Bell || Time.time < ready[body]) return;
        ready[body] = Time.time + Again;
        (State.Rings, State.Ringer, State.HasAnswered) = (State.Rings + 1, body, false);
        if (Jar is BagThing jar) Answer(Crew.Now.At(body), jar);
        Changed();
    }

    void Answer(RoomSpot from, BagThing jar)
    {
        RoomSpot at = At(jar);
        List<(int room, int port)> way = House.Now.Way(from.Room, at.Room);
        if (from.Room != at.Room && way.Count == 0) return;
        (State.HasAnswered, State.IsWeak, State.Room, State.Port) = (true, jar.Extra > 1, from.Room, from.Room == at.Room ? -1 : way[0].port);
        (State.Jar, State.Far) = (new RoomSpot(at.Room, at.At), Stretch.Between(from, at));
        Hunter.Now.Noise(at, State.IsWeak ? Carries * Weakly : Carries);
    }

    void Decide()
    {
        if (State.Night != Night.Now.State.Number)
        {
            // A kept game goes on in the same night: nothing is older.
            bool isKept = State.Night == 0;
            State.Night = Night.Now.State.Number;
            if (!isKept) foreach (BagThing thing in Bags.Now.State.Things.FindAll(t => t.What == Good.LonelyHeart && t.Extra > 0))
            {
                if (thing.Extra == Dead) Bags.Now.Remove(thing);
                else Bags.Now.Age(thing);
            }
            Changed();
        }
        if (Jar is BagThing jar && jar.Extra == 0 && !jar.IsCarried && jar.At.Room != Night.Now.Bedroom) Bags.Now.Age(jar);
    }

    // ---- On every computer

    protected override void Heard(LonelyHeartState before)
    {
        if (before == null) rings = State.Rings;
    }

    protected override void Update()
    {
        base.Update();
        if (Decides) Decide();
        if (OneUse.IsPressed(Good.Bell, Lives ? "Ring, and the heart answers" : "Ring. Nothing answers any more")) Ask(default);
        if (rings != State.Rings)
        {
            rings = State.Rings;
            Player ringer = Crew.Now.Bodies[State.Ringer];
            if (House.Now.IsPlaced(Crew.Now.At(State.Ringer).Room)) Mixer.Here.Play("Little bell", ringer.Eye.position + ringer.transform.forward * 0.4f, 0.7f);
            (since, beats) = (State.HasAnswered ? 0f : float.PositiveInfinity, 0);
            if (State.Ringer == Me && Lives && !State.HasAnswered) Tell("It does not answer. No way leads there", 2.5f);
        }
        since += Time.deltaTime;
        beat = Mathf.MoveTowards(beat, 0f, Time.deltaTime / Fades);
        if (beats < Beats && !float.IsInfinity(since) && since >= First + beats * Mathf.Lerp(Fast, Slow, State.Far / Furthest)) Beat();
        Shine();
        foreach (BagThing thing in Bags.Now.State.Things)
            if (thing.What == Good.LonelyHeart && Bags.Now.ThingOf(thing.Id) is LootThing seen) seen.GetComponent<JarLook>().Show(thing.Extra < Dead ? beat : 0f, thing.Extra > 1, thing.Extra >= Dead);
    }

    // At the door it is louder than in the jar: that is the door to take.
    void Beat()
    {
        beats++;
        beat = 1f;
        float loud = State.IsWeak ? Weakly : 1f;
        Sound(State.Jar, State.Port < 0 ? loud : 0.6f * loud);
        if (State.Port >= 0) Sound(Door, loud);
    }

    RoomSpot Door => new RoomSpot(State.Room, RouteLine.Inside(House.Now.PortOf(State.Room, State.Port)) + Vector3.up * DoorHigh);

    void Sound(RoomSpot at, float loud)
    {
        AudioSource made = FarSound.Play("Lonely beat", at, loud);
        if (made == null) return;
        made.minDistance = 4f;
        if (State.IsWeak) made.pitch *= 0.85f;
    }

    void Shine()
    {
        red.enabled = beat > 0f && State.Port >= 0 && House.Now.IsPlaced(State.Room);
        if (!red.enabled) return;
        red.transform.position = House.Now.World(Door);
        red.intensity = Bright * beat * (State.IsWeak ? Weakly : 1f);
        House.MarkLamp(red, State.Room);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
