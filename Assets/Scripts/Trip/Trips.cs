using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct TripAsk { public int Shroom; }

// Who trips, the same on every computer. What he sees is only on his own: Tripping. The host decides, and keeps by person who has seen the finale.
// Right after Night and before everybody who takes the view or the control, so that a trip has given both back by then.
[DefaultExecutionOrder(-39)]
public class Trips : Post<TripsState, TripAsk>, IKept
{
    const float Reach = 4.5f, SickHeard = 6f, Staggers = 1.2f, KnowEvery = 1f, TellsFrom = 3.4f, TellsTo = 7f;
    static readonly float[] Beats = { 4.6f, 5.7f, 6.7f, 7.5f };

    public static Trips Now { get; private set; }

    // By number.
    public Shroom[] Shrooms;
    public TripPlan Plan;

    readonly int[] sick = new int[Crew.Most];
    TripRules rules;
    bool isOn, isHeld, hadControl;
    int beat;
    float untilKnow;

    protected override string Line => "trips";
    static Player Mine => Crew.Now.Mine;
    static int Myself => Crew.Now.Me;
    Tripping Trip => Plan.Trip;

    // Below 0 for whoever is sober.
    public float SecondsOf(int body) => State.Seconds[body];
    // What he ate last.
    public TripKind KindOf(int body) => Shrooms[State.Shroom[body]].Kind;
    public bool IsRapt(int body) => TripRules.IsRapt(State.Seconds[body], State.Acts[body]) && !Hunter.Now.IsHidden(body);

    void Awake()
    {
        Now = this;
        rules = new TripRules(State);
    }

    void Start()
    {
        foreach (TripKind kind in (TripKind[])Enum.GetValues(typeof(TripKind))) Tune.Button($"Night/Trip/Eat {kind}", () => { if (Decides) Begin(Myself, Array.Find(Shrooms, s => s.Kind == kind)); }, this);
        Tune.Button("Night/Trip/To the next act", () => { if (isOn && Trip.Seconds < Trip.Ending) GoTo(Array.Find(Trip.Parts, p => p.From > Trip.Seconds).From); }, this);
        Tune.Button("Night/Trip/To the ending", () => { if (isOn) GoTo(Trip.Ending); }, this);
        Tune.Button("Night/Trip/Everybody gets the finale again", () => { if (Decides) rules.Kept = new TripBook(); }, this);
        Tune.Text("Night/Trip/Now", () => string.Join("  ", Array.ConvertAll(State.Seconds, s => s < 0f ? "-" : $"{s:0}")) + $", had {State.Had}", this);
    }

    // For whoever tests.
    public void GoTo(float seconds)
    {
        if (!Decides || !isOn) return;
        State.Seconds[Myself] = seconds;
        Trip.GoTo(seconds);
        Changed();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- With the game

    public string KeptName => "trips";
    public string Keep() => JsonUtility.ToJson(rules.Kept);
    public void GiveBack(string words) => rules.Kept = JsonUtility.FromJson<TripBook>(words);

    // ---- For everybody

    public string PromptFor(Shroom shroom)
    {
        if (!shroom.IsHere || State.Seconds[Myself] >= 0f) return "";
        if (!MayTrip(Myself)) return Prompts.No("Not now.");
        return Bags.Now.IsLaden(Myself) ? Prompts.No("Your arms are full") : $"Eat the {shroom.Kind.ToString().ToLowerInvariant()} one";
    }

    public void Eat(Shroom shroom) => Ask(new TripAsk { Shroom = shroom.Number });

    static bool MayTrip(int body) => TripRules.MayTrip(Crew.Now.IsPlaying(body), Night.Now.State.Phase == NightPhase.Out && !Night.Now.IsTurning, Night.Now.IsLoose(body), Hunter.Now.Drags(body) || LastBlow.Now.Has(body), GreatDoor.IsBlown || GreatDoor.IsEnd || GreatDoor.Now.State.Left >= 0f);

    // ---- Where it is decided

    protected override void Judge(TripAsk ask, int body)
    {
        if (ask.Shroom < 0 || ask.Shroom >= Shrooms.Length || !MayTrip(body) || Hunter.Now.IsHidden(body) || Bags.Now.IsLaden(body) || !rules.MayEat(body)) return;
        RoomSpot at = Crew.Now.At(body);
        Vector3 shroom = House.Now.Rooms[NightRing.Drug].transform.InverseTransformPoint(Shrooms[ask.Shroom].transform.position);
        if (at.Room == NightRing.Drug && Vector3.Distance(at.At, shroom) <= Reach) Begin(body, Shrooms[ask.Shroom]);
    }

    void Begin(int body, Shroom shroom)
    {
        if (!rules.MayEat(body)) return;
        rules.Eat(body, Session.PersonOf(body), shroom.Number, shroom.Kind, (uint)UnityEngine.Random.Range(1, int.MaxValue));
        Changed();
    }

    void Decide()
    {
        if ((untilKnow -= Time.deltaTime) <= 0f) Know();
        for (int body = 0; body < Crew.Most; body++)
        {
            if (State.Seconds[body] < 0f) continue;
            if (!MayTrip(body))
            {
                rules.Stop(body);
                Changed();
                continue;
            }
            int wasSick = State.Sick[body];
            bool isOver = rules.Step(body, Time.deltaTime);
            if (State.Sick[body] != wasSick) Hunter.Now.Noise(Crew.Now.At(body), SickHeard);
            if (isOver || State.Sick[body] != wasSick) Changed();
            if (!isOver || !TripRules.HasFinale(State.Acts[body])) continue;
            // Whoever saw the finale never sees it again, also when the game stops now.
            NightSave.Keep(Night.Now.State);
            Know();
        }
    }

    // Somebody can come in, or have another body than before.
    void Know()
    {
        untilKnow = KnowEvery;
        foreach (int body in Crew.Now.Playing) if (rules.Know(body, Session.PersonOf(body))) Changed();
    }

    // ---- On every computer

    // Whoever comes in later does not hear what is over.
    protected override void Heard(TripsState before)
    {
        if (before == null) State.Sick.CopyTo(sick, 0);
    }

    protected override void Update()
    {
        base.Update();
        if (Decides) Decide();
        else for (int body = 0; body < Crew.Most; body++) if (State.Seconds[body] >= 0f) State.Seconds[body] += Time.deltaTime;
        ShowMine();
        ShowShrooms();
        for (int body = 0; body < Crew.Most; body++) if (sick[body] != State.Sick[body]) BeSick(body);
    }

    void ShowMine()
    {
        bool isNow = State.Seconds[Myself] >= 0f && MayTrip(Myself);
        if (isNow && !isOn)
        {
            (isOn, beat) = (true, 0);
            Plan.Fill(Crew.Now);
            Plan.Begin(State.Seeds[Myself], TripRules.Turns(State.Seeds[Myself], State.Acts[Myself]), State.Seconds[Myself]);
        }
        if (!isNow) Wake();
        if (!isOn) return;
        float at = State.Seconds[Myself];
        // Whoever has seen it all knows better.
        if (at > TellsFrom && at < TellsTo && Trip.HasFinale) Mine.Tell("They don't work.");
        if (beat < Beats.Length && at > Beats[beat])
        {
            if (at - Beats[beat] < 0.5f) Mixer.Here.Play("Trip heart", Mine.Eye.position, 0.35f + 0.15f * beat);
            beat++;
        }
        HoldMine(TripRules.IsRapt(at, State.Acts[Myself]));
    }

    // At once everything as it was. Hunter calls it too, before his scare takes the view.
    public void Wake()
    {
        if (!isOn) return;
        isOn = false;
        Plan.Stop();
        HoldMine(false);
    }

    // The body stands there and does nothing, but it still falls. Whatever gives the control back halfway, such as a menu, gets it after the finale.
    void HoldMine(bool isNow)
    {
        if (isNow && Mine.HasControl) (hadControl, Mine.HasControl) = (true, false);
        if (isNow) Mine.Move(Vector2.zero, false, false, Time.deltaTime);
        if (isHeld && !isNow && hadControl) (hadControl, Mine.HasControl) = (false, true);
        isHeld = isNow;
    }

    void ShowShrooms()
    {
        foreach (Shroom shroom in Shrooms) shroom.IsHere = State.Seconds[Myself] < 0f || State.Shroom[Myself] != shroom.Number;
    }

    void BeSick(int body)
    {
        sick[body] = State.Sick[body];
        if (body == Myself) Mine.Stagger(Staggers);
        if (House.Now.IsPlaced(Crew.Now.At(body).Room)) Mixer.Here.Play("Retches", Crew.Now.Bodies[body].Eye.position, 0.8f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
