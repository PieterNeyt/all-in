using System;
using UnityEngine;

public enum ClockWish : byte { Grab, Leave, Hit }

public struct ClockAsk
{
    public ClockWish What;
}

// The clock room, a game of timing: the thin one hangs on the lever, the strong one pulls him down by the chain, and then seven times together under the pendulum. "Now! NOW!"
[DefaultExecutionOrder(-25)]
public class ClockGame : RoomGame<ClockState, ClockAsk>
{
    const float Angle = 22f, Bob = 0.9f, Thick = 0.2f, Beside = 0.75f, Knock = 5.5f, LeverDown = 80f, LeverReach = 1.7f, HitPause = 1.2f, ComputerWaits = 1.3f, MinutesPerSecond = 50f, WheelJump = 6f;

    public Transform Pendulum, Lever, HourHand, MinuteHand;
    // At the feet of whoever hangs on the lever.
    public Transform Place;
    public Transform[] Wheels;
    public float[] Turns, Phases, Ratios;
    // How far a wheel jumps with every beat, and how far below its joint the bob hangs.
    public float TurnPerBeat, BobLow;

    ClockRules rules;
    Quaternion leverUp;
    float swing, left, breath, down, minutes = -20f, turned, shownTurn, sinceHit = HitPause, waits;
    int hour, late, beat = -1;

    public override bool IsDone => State.Hour >= ClockRules.Breakfast;
    protected override int Progress => State.Hour + (State.Left > 0f ? 1 : 0);

    void Awake() => leverUp = Lever.localRotation;

    protected override void Start()
    {
        base.Start();
        if (Decides) rules = new ClockRules(State);
        Stage.Chain.Tugged += Tugged;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Stage != null) Stage.Chain.Tugged -= Tugged;
    }

    void Tugged(Player who)
    {
        if (Decides && rules != null && rules.Tug(Array.IndexOf(Stage.Bodies, who))) Changed();
    }

    public override string PromptOf(int handle)
    {
        if (IsDone || State.Left > 0f) return "";
        return State.Holder == Me ? "Let go" : State.Holder < 0 ? "Hang on it" : "";
    }

    public override void Use(int handle)
    {
        if (!IsDone) Ask(new ClockAsk { What = State.Holder == Me ? ClockWish.Leave : ClockWish.Grab });
    }

    protected override void Judge(ClockAsk ask, int body)
    {
        if (rules == null) return;
        if (ask.What == ClockWish.Hit) rules.Hit(body);
        else if (!(ask.What == ClockWish.Grab ? rules.Grab(body, body == Thin) : rules.Leave(body))) return;
        waits = 0f;
        Changed();
    }

    protected override void Decide(float delta)
    {
        if (rules.Step(delta)) Changed();
        for (int i = 0; i < 2; i++)
        {
            if (!IsHere(i))
            {
                if (rules.Leave(i)) Changed();
                continue;
            }
            Vector3 at = At(BodyOf(i));
            int side = Mathf.Abs(at.z) < Beside || at.y > 1f ? 0 : at.z > 0f ? 1 : -1;
            if (rules.Stand(i, side)) Changed();
        }
        HelpOut(delta);
    }

    void HelpOut(float delta)
    {
        waits += delta;
        if (waits < ComputerWaits) return;
        if (State.Holder >= 0)
        {
            // Without a chain nobody can pull him down; then he is just heavy enough.
            if ((!Stage.Chain.IsOn || IsComputer(1 - State.Holder)) && rules.Tug(1 - State.Holder)) Changed();
        }
        else if (IsComputer(Thin) && (Stage.Me.transform.position - Place.position).magnitude < LeverReach && rules.Grab(Thin, true)) Changed();
    }

    protected override Vector3? Seat(int body) => State.Holder == body ? Room.transform.InverseTransformPoint(Place.position) + Vector3.up * 0.12f : (Vector3?)null;

    protected override string Hint(Player me)
    {
        if (State.Left > 0f) return "Under the pendulum. Both of you, in one swing.";
        if (State.Holder == Me) return "Too stiff. Somebody heavy has to pull you down.";
        if (State.Holder >= 0) return "Pull the chain. R.";
        return Me == Thin ? "There is a lever up the stairs. A high one." : "The lever up the stairs is for somebody tall.";
    }

    protected override void Heard(ClockState before)
    {
        float off = Mathf.Repeat(State.Swing - swing + ClockRules.Loop / 2f, ClockRules.Loop) - ClockRules.Loop / 2f;
        if (before == null || Mathf.Abs(off) > 0.12f) swing = State.Swing;
    }

    protected override void Show(float delta)
    {
        Breathe(delta);
        if (Decides) swing = State.Swing;
        else if (breath <= 0f) swing = Mathf.Repeat(swing + delta, ClockRules.Loop);
        Pendulum.localRotation = Quaternion.Euler(0f, 0f, Angle * Mathf.Sin(swing / ClockRules.Period * 2f * Mathf.PI));
        if (breath <= 0f && IsHere(Me)) Mixer.Here.FollowAir("Room clock", swing);
        Turn(delta);
        Pull(delta);
        Strike(delta);
        sinceHit += delta;
        if (breath <= 0f && sinceHit > HitPause && IsHere(Me)) Meet();
    }

    // The host breathes in, and the castle waits.
    void Breathe(float delta)
    {
        float before = breath;
        if (Decides) breath = State.Breath;
        else if (State.Breath <= 0f) breath = 0f;
        else breath = before <= 0f ? State.Breath : Mathf.Max(0.01f, before - delta);
        if (before <= 0f && breath > 0f)
        {
            Mixer.Here.Hold(ClockRules.BreathTime);
            Sound("Breath", World(Vector3.up * 6f), 1f, 0.55f);
        }
        if (before > 0f && breath <= 0f && Decides) Host("rooms.clock.host");
    }

    // The wheels jump two teeth with every beat.
    void Turn(float delta)
    {
        int now = (int)(swing / ClockRules.Period * 2f);
        if (now != beat && beat >= 0) turned += TurnPerBeat;
        beat = now;
        if (shownTurn == turned) return;
        shownTurn = Mathf.MoveTowards(shownTurn, turned, TurnPerBeat * WheelJump * delta);
        for (int i = 0; i < Wheels.Length; i++) Wheels[i].localRotation = Quaternion.Euler(0f, Turns[i], 0f) * Quaternion.Euler(0f, 0f, Phases[i] + shownTurn * Ratios[i]);
    }

    // It creeps back up; how far it is tells how long you have.
    void Pull(float delta)
    {
        if (State.Left > 0f && left <= 0f) Sound("Rack wheel", Lever.position, 1f, 0.7f);
        if (Decides || State.Left <= 0f || left <= 0f) left = State.Left;
        else if (breath <= 0f) left = Mathf.Max(0.01f, left - delta);
        if (State.Late != late) Sound("Door bangs", Lever.position, 0.8f, 1.4f);
        late = State.Late;
        float wanted = IsDone ? 1f : left > 0f ? Mathf.Clamp01(0.15f + 0.85f * left / ClockRules.Whole(State)) : State.Holder >= 0 ? 0.06f : 0f;
        down = Mathf.MoveTowards(down, wanted, delta * 2.5f);
        Lever.localRotation = leverUp * Quaternion.Euler(LeverDown * down, 0f, 0f);
    }

    void Strike(float delta)
    {
        if (State.Hour > hour)
        {
            Sound("Clock strike", HourHand.position, 1f, IsDone ? 0.85f : 1f);
            if (IsDone) Mixer.Here.Sting("Music won");
        }
        else if (State.Hour < hour) Sound("Clock laugh", HourHand.position, 0.7f);
        hour = State.Hour;
        // Twenty to twelve, until somebody pulls the lever. Then it goes by hours.
        float wanted = State.Left > 0f || State.Hour > 0 ? State.Hour * 60f : -20f;
        if (minutes == wanted) return;
        minutes = Mathf.MoveTowards(minutes, wanted, delta * MinutesPerSecond);
        HourHand.localRotation = Quaternion.Euler(0f, 0f, 0.5f * minutes);
        MinuteHand.localRotation = Quaternion.Euler(0f, 0f, 6f * minutes);
    }

    // Everybody feels it on the computer where he plays; the body of the computer is always just quick enough.
    void Meet()
    {
        Player who = Stage.Me;
        Vector3 bob = Room.transform.InverseTransformPoint(Pendulum.TransformPoint(Vector3.down * BobLow)), me = At(who);
        float chest = Mathf.Clamp(bob.y, me.y + 0.2f, me.y + who.Physique.Tall - 0.2f), reach = Bob + who.Physique.Radius, aside = me.x - bob.x, high = chest - bob.y, ahead = me.z - bob.z;
        // It hangs like a plate: wide in the way it swings, thin across.
        if (aside * aside + high * high > reach * reach || Mathf.Abs(ahead) > Thick + who.Physique.Radius) return;
        sinceHit = 0f;
        float way = Mathf.Sign(Mathf.Cos(swing / ClockRules.Period * 2f * Mathf.PI));
        who.Nudge(Room.transform.TransformDirection(new Vector3(way * 0.6f, 0f, ahead >= 0f ? 1f : -1f).normalized * Knock));
        who.Stumble();
        Sound("Door bangs", who.Eye.position, 0.9f, 0.7f);
        Ask(new ClockAsk { What = ClockWish.Hit });
    }

    protected override void Skip()
    {
        if (State.Left <= 0f) State.Left = ClockRules.Whole(State);
        else if (!IsDone) State.Hour++;
    }
}
