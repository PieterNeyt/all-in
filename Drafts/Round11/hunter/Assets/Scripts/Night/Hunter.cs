using System;
using UnityEngine;

public enum HunterWhat { Noise, Hide, ComeOut }

[Serializable]
public struct HunterAsk
{
    public int What, Which;
    public RoomSpot At;
    public float Reach;
}

// He himself: where he goes, what he hears and whom he takes. The mind is HunterRules and only runs where it is decided; every computer draws him where his room stands.
// After the players, House and Gait, before DemonLook.
[DefaultExecutionOrder(43)]
public class Hunter : Post<HunterState, HunterAsk>
{
    const float Glides = 0.1f, Jump = 2.5f, FallsOver = 0.4f, Lies = 85f, LiesHigh = 0.35f, HeadHigh = 1.7f;
    const float NeckAside = 35f, NeckUp = 20f, LowEye = 0.25f, DragsBehind = 0.9f, DragEye = 0.35f, DragUp = -25f, BackHigh = 0.15f;
    public static Hunter Now { get; private set; }

    public DemonLook Look;

    HunterRules rules;
    HunterCastle castle;
    readonly Walker[] walkers = new Walker[Crew.Most];
    readonly HunterPrey[] prey = new HunterPrey[Crew.Most];
    readonly int[] hidden = { -1, -1, -1, -1 };
    RoomSpot drawn;
    Vector3 glide;
    bool isOut, isDrawn, isTaken, isScaring;
    float lying;
    int before = -1;

    protected override string Line => "hunter";
    static Player Mine => Crew.Now.Mine;
    static NightPhase Phase => Night.Now.State.Phase;
    bool HoldsMe => State.Mood == HunterMood.Drags && State.Prey == Crew.Now.Me;

    void Awake() => Now = this;

    void Start()
    {
        castle = new HunterCastle(House.Now);
        for (int i = 0; i < Crew.Most; i++) walkers[i] = Crew.Now.Bodies[i].GetComponentInChildren<Walker>(true);
        if (!Decides) return;
        rules = new HunterRules(castle, State, Night.Now.Bedroom, Night.Now.DoorOut, UnityEngine.Random.Range(0, int.MaxValue)) { Grabbed = Bags.Now.DropAll, Took = Night.Now.Tie };
        Tune.Text("Night/Hunter", () => $"{State.Mood} in {State.At.Room}, after {State.Prey}, stuck {rules.Stuck}", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- For everybody

    // Something made a noise that carries this many metres. Call it once, on the computer of whoever made it.
    public void Noise(RoomSpot at, float reach) => Ask(new HunterAsk { What = (int)HunterWhat.Noise, At = at, Reach = reach });

    // Only where it is decided. He lets go and flees, or lies down for a while.
    public void Scare(float seconds)
    {
        rules.Scare(seconds);
        Changed();
    }

    public void Daze(float seconds)
    {
        rules.Daze(seconds);
        Changed();
    }

    public bool IsHidden(int body) => State.Hidden[body] >= 0;
    public bool IsTaken(HidePlace place) => Array.IndexOf(State.Hidden, castle.CodeOf(place)) >= 0;
    public void Hide(HidePlace place) => Ask(new HunterAsk { What = (int)HunterWhat.Hide, Which = castle.CodeOf(place) });

    // ---- Where it is decided

    protected override void Judge(HunterAsk ask, int body)
    {
        switch ((HunterWhat)ask.What)
        {
            case HunterWhat.Noise: rules.Noise(ask.At, ask.Reach); break;
            case HunterWhat.Hide: rules.Hide(body, ask.Which); break;
            case HunterWhat.ComeOut: rules.ComeOut(body); break;
        }
        Changed();
    }

    void Decide()
    {
        LookAtPeople();
        bool wasOut = isOut;
        isOut = Phase is NightPhase.Out or NightPhase.Demon;
        if (isOut || wasOut) Changed();
        if (isOut && !wasOut) rules.Begin(prey);
        if (!isOut && wasOut) rules.GoAway();
        if (isOut) rules.Step(Time.deltaTime, Night.Now.Danger, prey);
    }

    void LookAtPeople()
    {
        Array.Clear(prey, 0, prey.Length);
        foreach (int body in Crew.Now.Playing)
        {
            BodyState state = Crew.Now.StateOf(body);
            Physique size = Physique.Of((Speaker)body);
            prey[body] = new HunterPrey
            {
                IsLoose = !Night.Now.IsTied(body), At = Crew.Now.At(body), IsLow = state.Crouched > 0.5f,
                Eye = size.Eye - (size.Tall - size.Low) * state.Crouched, Speed = new Vector3(state.Speed.x, 0f, state.Speed.z).magnitude,
                Loudness = Crew.Now.Loudness(body), HasLight = Tools.Now.IsLit(body), IsLaden = Bags.Now.IsLaden(body),
            };
        }
        // Whoever left the game leaves his place too.
        for (int i = 0; i < Crew.Most; i++) if (IsHidden(i) && !prey[i].IsLoose) rules.ComeOut(i);
    }

    // ---- On every computer

    protected override void Update()
    {
        if (Decides) Decide();
        base.Update();
        ShowHiding();
        ShowTaking();
    }

    void ShowHiding()
    {
        int me = Crew.Now.Me;
        bool wasIn = hidden[me] >= 0;
        for (int i = 0; i < Crew.Most; i++)
        {
            int now = State.Hidden[i], was = hidden[i];
            if (now == was) continue;
            hidden[i] = now;
            castle.HideOf(now >= 0 ? now : was).Swing();
            if (i != me || now >= 0 || Night.Now.IsTied(me)) continue;
            Mine.Seated = 0f;
            Mine.Place(House.Now.World(castle.FrontOf(was)) + Vector3.up * 0.05f, Mine.transform.eulerAngles.y, 0f);
        }
        int opened = State.IsOpening ? State.Before : -1;
        if (opened != before && opened >= 0) castle.HideOf(opened).Swing();
        before = opened;
        if (hidden[me] < 0) return;
        StayIn(castle.HideOf(hidden[me]));
        // The click that brought him in is no click to go out.
        if (!wasIn || !Mine.HasControl) return;
        Mine.Tell($"{Prompts.Key(Do.Use)} Come out");
        if (Keys.Down(Do.Use)) Ask(new HunterAsk { What = (int)HunterWhat.ComeOut });
    }

    // The eyes stay where the place has them, and the neck only goes so far.
    static void StayIn(HidePlace place)
    {
        Transform spot = place.transform;
        Vector3 eye = place.Kind == HideKind.Cupboard ? place.Eye.position : spot.position + Vector3.up * (place.Kind == HideKind.Low ? LowEye : Mine.EyeHeight);
        float ahead = spot.eulerAngles.y, aside = Mathf.DeltaAngle(ahead, Mine.transform.eulerAngles.y);
        Mine.Seated = eye.y - spot.position.y;
        Mine.Place(new Vector3(eye.x, spot.position.y, eye.z), ahead + Mathf.Clamp(aside, -NeckAside, NeckAside), Mathf.Clamp(Mine.State.Up, -NeckUp, NeckUp));
    }

    // He has whoever plays here: the scare on this screen, which ends in black, and then the floor goes past until he lets go or NightTied takes over.
    void ShowTaking()
    {
        if (HoldsMe && !isTaken)
        {
            (isTaken, isScaring, Mine.HasControl) = (true, true, false);
            Look.gameObject.SetActive(true);
            Look.Become(Night.Now.Danger);
            Look.Scare(Crew.Now.View, () => isScaring = false);
        }
        if (!isTaken || isScaring || HoldsMe) return;
        (isTaken, Mine.HasControl) = (false, true);
        if (!Night.Now.IsTied(Crew.Now.Me)) Mine.Seated = 0f;
    }

    void LateUpdate()
    {
        for (int i = 0; i < Crew.Most; i++) if (IsHidden(i) && castle.HideOf(State.Hidden[i]) is { Kind: HideKind.Low } place) Lay(i, place.transform.position - place.transform.right * (Crew.Now.Bodies[i].EyeHeight / 2f), place.transform.right);
        // Before the night NightStare moves him, and during the scare he moves himself.
        if (isScaring || Phase is NightPhase.Locked or NightPhase.Stare) return;
        bool isSeen = State.Mood != HunterMood.Away && House.Now.IsPlaced(State.At.Room);
        if (Look.gameObject.activeSelf != isSeen) Look.gameObject.SetActive(isSeen);
        if (!isSeen)
        {
            isDrawn = false;
            return;
        }
        Glide();
        Quaternion room = House.Now.Rooms[drawn.Room].transform.rotation;
        lying = Mathf.MoveTowards(lying, State.Dazed > 0f ? 1f : 0f, Time.deltaTime / FallsOver);
        float down = Mathf.SmoothStep(0f, 1f, lying);
        Look.transform.SetPositionAndRotation(House.Now.World(drawn) + Vector3.up * (LiesHigh * down), room * Quaternion.Euler(0f, drawn.Turn, 0f) * Quaternion.Euler(-Lies * down, 0f, 0f));
        Look.Become(Night.Now.Danger);
        Look.Move(room * glide, LooksAt(room), State.Mood);
        if (State.Mood == HunterMood.Drags && !Night.Now.IsTied(State.Prey)) Drag(State.Prey, room * Quaternion.Euler(0f, drawn.Turn, 0f) * Vector3.forward);
    }

    // On his back with the head at the hand of the demon, on every computer; whoever it is moves his own body and looks at where he came from.
    void Drag(int body, Vector3 ahead)
    {
        Vector3 head = House.Now.World(drawn) - ahead * DragsBehind;
        if (body == Crew.Now.Me)
        {
            Mine.Seated = DragEye;
            Mine.Place(head + Vector3.up * 0.05f, Quaternion.LookRotation(-ahead).eulerAngles.y, DragUp);
        }
        Lay(body, head, -ahead);
    }

    // After Gait, that lets him stand.
    void Lay(int body, Vector3 head, Vector3 toFeet)
    {
        if (Crew.Now.Bodies[body].gameObject.activeSelf) walkers[body].transform.SetPositionAndRotation(head + toFeet * Crew.Now.Bodies[body].EyeHeight + Vector3.up * BackHigh, Quaternion.LookRotation(toFeet) * Quaternion.Euler(-90f, 0f, 0f));
    }

    // In places of the room, so that it does not matter when the room itself is put elsewhere.
    void Glide()
    {
        RoomSpot to = State.At;
        if (isDrawn && drawn.Room != to.Room && House.Now.IsPlaced(drawn.Room))
        {
            Transform from = House.Now.Rooms[drawn.Room].transform, there = House.Now.Rooms[to.Room].transform;
            glide = there.InverseTransformDirection(from.TransformDirection(glide));
            drawn = new RoomSpot(to.Room, there.InverseTransformPoint(from.TransformPoint(drawn.At)), drawn.Turn + from.eulerAngles.y - there.eulerAngles.y);
        }
        if (!isDrawn || drawn.Room != to.Room || (drawn.At - to.At).magnitude > Jump) (drawn, glide) = (to, Vector3.zero);
        isDrawn = true;
        drawn.At = Vector3.SmoothDamp(drawn.At, to.At, ref glide, Glides);
        drawn.Turn = Mathf.LerpAngle(drawn.Turn, to.Turn, 1f - Mathf.Exp(-Time.deltaTime / Glides));
    }

    Vector3 LooksAt(Quaternion room)
    {
        // Whom he drags he does not look at, but at where he goes.
        if (State.Prey >= 0 && State.Mood != HunterMood.Drags && Crew.Now.Bodies[State.Prey].gameObject.activeSelf) return Crew.Now.Bodies[State.Prey].Eye.position;
        return House.Now.World(drawn) + room * Quaternion.Euler(0f, drawn.Turn, 0f) * Vector3.forward * 5f + Vector3.up * HeadHigh;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
