using System;
using System.Linq;
using UnityEngine;

public enum HunterWhat { Noise, Hide, ComeOut }

[Serializable]
public struct HunterAsk
{
    public int What, Which;
    public RoomSpot At;
    public float Reach;
    // Through the loose back of a cupboard.
    public bool IsThrough;
}

// He himself: where he goes, what he hears and whom he takes. The mind is HunterRules and only runs where it is decided; every computer draws him where his room stands.
// After the players, House and Gait, before DemonLook.
[DefaultExecutionOrder(43)]
public class Hunter : Post<HunterState, HunterAsk>
{
    // Seconds of leaning before the loose back of a cupboard gives, and how near his place somebody has come through it before he stands as all who hide.
    const float GivesAfter = 0.6f, AtHisPlace = 0.4f;
    const float Glides = 0.1f, CatchesUp = 14f, FallsOver = 0.4f, Lies = 85f, LiesHigh = 0.35f, HeadHigh = 1.7f;
    const float NeckAside = 35f, NeckUp = 20f, LowEye = 0.25f, BackHigh = 0.15f;
    // Degrees a second.
    const float Creaks = 38f;
    // Of a scream elsewhere: half as loud after this many metres, a shut door counts as some more, and how near a doorway it is loudest.
    const float ScreamHalves = 200f, ScreamDoor = 4f, ScreamNear = 15f, ScreamCalm = 0.4f;
    // With nothing in between it would clip; a shut leaf takes off more than this by itself.
    const float ScreamOpen = 0.5f;
    // Metres from which the freed one comes to look at what draws him.
    const float Lured = 16f;

    public static Hunter Now { get; private set; }

    public DemonLook Look;

    public HunterCastle Castle => castle;

    NightTurn turn;
    HunterRules rules;
    HunterCastle castle;
    HunterActs acts;
    float shoulders, peeks, ajar;
    float leansFor;
    readonly Walker[] walkers = new Walker[Crew.Most];
    readonly Face[] faces = new Face[Crew.Most];
    readonly HunterPrey[] prey = new HunterPrey[Crew.Most];
    readonly int[] hidden = { -1, -1, -1, -1 };
    RoomSpot drawn;
    Vector3 glide;
    bool isOut, isDrawn, isTaken, isScaring, hasToBegin;
    // The room he was in a frame ago.
    int wasIn = -1;
    Renderer[] unseen;
    float lying;
    int before = -1;
    bool wasTaking;
    float heardAt = float.NegativeInfinity;

    protected override string Line => "hunter";
    static Player Mine => Crew.Now.Mine;
    static NightPhase Phase => Night.Now.State.Phase;
    // He or his minion, until the ropes hold him.
    public bool HoldsMe => Drags(Crew.Now.Me);
    public bool Drags(int body) => IsBefore(body) || Minions.Now.Has(body);
    // He himself, face to face.
    public bool HasMe => IsBefore(Crew.Now.Me);
    bool IsBefore(int body) => State.Mood == HunterMood.Drags && State.Prey == body;

    // In the film of his change he is in no room.
    public bool IsFilmed => turn.IsOn;

    void Awake() => Now = this;

    void Start()
    {
        castle = new HunterCastle(House.Now);
        acts = new HunterActs(castle);
        Look.gameObject.SetActive(false);
        turn = gameObject.AddComponent<NightTurn>();
        turn.Look = Look;
        for (int i = 0; i < Crew.Most; i++) (walkers[i], faces[i]) = (Crew.Now.Bodies[i].GetComponentInChildren<Walker>(true), Crew.Now.Bodies[i].GetComponentInChildren<Face>(true));
        if (!Decides) return;
        rules = new HunterRules(castle, State, Night.Now.Bedroom, Night.Now.DoorOut, UnityEngine.Random.Range(0, int.MaxValue)) { Took = Take };
        Tune.Text("Night/Hunter", () => $"{State.Mood} in {State.At.Room}, after {State.Prey}, stuck {rules.Stuck}\n{rules.Mind()}", this);
        Tune.Above("Night/Show his mind", Look.Walker.Head, () => $"{State.Mood}\n{rules.Mind()}");
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- For everybody

    // Who hunts here now, he or Gerald on the last day, and where that one is.
    public bool IsAbout => LordHunt.IsOn || State.Mood != HunterMood.Away;
    public RoomSpot Where => LordHunt.IsOn ? LordHunt.Now.State.At : State.At;
    // A rope does nothing to him now.
    public bool IsDazed => LordHunt.IsOn ? LordHunt.Now.State.Mood is LordMood.Wakes or LordMood.Throws or LordMood.Reels or LordMood.Beheads : State.Dazed > 0f;

    // Something made a noise that carries this many metres. Call it once, on the computer of whoever made it.
    public void Noise(RoomSpot at, float reach) => Ask(new HunterAsk { What = (int)HunterWhat.Noise, At = at, Reach = reach });

    // Only where it is decided. He comes to this place, see HunterRules.
    public void Call(RoomSpot at, float danger)
    {
        rules.Call(at, danger);
        Changed();
    }

    // Gives how long he is busy with whoever he has now.
    float Take(int body)
    {
        ForgetBack(body);
        float seconds = Night.Now.Catch(body, State.At);
        State.Kills = LastBlow.Now.Has(body);
        return seconds;
    }

    // The last life: nothing makes him let go any more.
    bool IsKilling => State.Mood == HunterMood.Drags && State.Kills;

    // Only where it is decided. He lets go and flees, or lies down for a while.
    public void Scare(float seconds)
    {
        if (LordHunt.IsOn)
        {
            LordHunt.Now.Daze(LordHunt.Startled);
            return;
        }
        if (IsKilling) return;
        LetGoOfPrey();
        rules.Scare(seconds);
        Changed();
    }

    public void Daze(float seconds)
    {
        if (LordHunt.IsOn)
        {
            LordHunt.Now.Daze(seconds);
            return;
        }
        if (IsKilling) return;
        LetGoOfPrey();
        rules.Daze(seconds);
        Changed();
    }

    // Only where it is decided. Something thrown hit him: he goes down, and then he comes for whoever threw it.
    public void Strike(int body, float seconds)
    {
        Daze(seconds);
        if (LordHunt.IsOn || IsKilling) return;
        rules.Anger(body);
        Changed();
    }

    // Only where it is decided. False when he does not come.
    public bool Lure(RoomSpot at, float seconds)
    {
        if (LordHunt.IsOn)
        {
            LordHunt.Now.Noise(at, Lured);
            return true;
        }
        bool comes = rules.Lure(at, seconds);
        Changed();
        return comes;
    }

    void LetGoOfPrey()
    {
        if (State.Mood == HunterMood.Drags) LetGo(State.Prey);
    }

    // Only where it is decided. Whoever has this body, he or the minion, lets go of it.
    public void LetGo(int body)
    {
        if (!Drags(body) || IsBefore(body) && IsKilling) return;
        // With somebody else before him he keeps that one.
        if (IsBefore(body) || State.Mood != HunterMood.Drags) rules.LetGo();
        Minions.Now.Drop(body);
        Changed();
    }

    public bool IsHidden(int body) => State.Hidden[body] >= 0;
    public bool IsTaken(HidePlace place) => Array.IndexOf(State.Hidden, castle.CodeOf(place)) >= 0;
    public bool IsIn(int body, HidePlace place) => State.Hidden[body] == castle.CodeOf(place);
    public void Hide(HidePlace place, bool isThrough = false) => Ask(new HunterAsk { What = (int)HunterWhat.Hide, Which = castle.CodeOf(place), IsThrough = isThrough });

    public void ComeOut(bool isThrough = false) => Ask(new HunterAsk { What = (int)HunterWhat.ComeOut, IsThrough = isThrough });

    // Only where it is decided: somebody or something takes him out of it.
    public void PullOut(int body)
    {
        ForgetBack(body);
        rules.ComeOut(body);
        Changed();
    }

    // He came in through the loose back, but he does not leave by it: otherwise his own computer lets him crawl away.
    void ForgetBack(int body) => State.Through &= ~(1 << body);

    // On a guest: his place, sooner than the state that waits for whatever was lost before it.
    public void Hear(Moved moved)
    {
        if (moved.Him.Room < 0 || moved.At <= heardAt) return;
        (State.At, heardAt) = (moved.Him, moved.At);
    }

    protected override void Heard(HunterState before)
    {
        if (before != null && before.Mood != HunterMood.Away) State.At = before.At;
    }

    // ---- Where it is decided

    protected override void Judge(HunterAsk ask, int body)
    {
        switch ((HunterWhat)ask.What)
        {
            case HunterWhat.Noise when Woods.StopsNight || Woods.IsAt(ask.At): return;
            case HunterWhat.Noise when LordHunt.IsOn: LordHunt.Now.Noise(ask.At, ask.Reach); break;
            case HunterWhat.Noise: rules.Noise(ask.At, ask.Reach); break;
            case HunterWhat.Hide when Maid.Now.Has(body) || Bride.Now.Has(body): return;
            case HunterWhat.Hide: rules.Hide(body, ask.Which); break;
            case HunterWhat.ComeOut: rules.ComeOut(body); break;
        }
        if (ask.What != (int)HunterWhat.Noise) State.Through = ask.IsThrough ? State.Through | 1 << body : State.Through & ~(1 << body);
        Changed();
    }

    void Decide()
    {
        if (Night.Now.IsTurning || Woods.StopsNight) return;
        LookAtPeople();
        bool wasOut = isOut;
        isOut = Phase is NightPhase.Out or NightPhase.Demon && !LastDay.Now.IsOn;
        if (isOut || wasOut) Changed();
        NightState night = Night.Now.State;
        rules.IsDeaf = Night.Now.IsNow(NightEvent.Thunder) && EventRules.IsRolling(night.Seed, night.Left);
        if (isOut && !wasOut) (hasToBegin, rules.Quiet) = (true, HunterRules.QuietOf(night.Number));
        if (isOut && hasToBegin && rules.Begin(prey, night.Event == NightEvent.Rich ? night.EventRoom : -1))
        {
            hasToBegin = false;
        }
        if (!isOut && wasOut) rules.GoAway();
        if (isOut) rules.Step(Time.deltaTime, Night.Now.Danger, prey);
    }

    void LookAtPeople()
    {
        Array.Clear(prey, 0, prey.Length);
        rules.Players = Crew.Now.Playing.Count(body => !Night.Now.IsDead(body) && !Woods.Holds(body));
        foreach (int body in Crew.Now.Playing)
        {
            BodyState state = Crew.Now.StateOf(body);
            Physique size = Physique.Of((Speaker)body);
            bool isHung = Night.Now.IsTied(body);
            prey[body] = new HunterPrey
            {
                IsHung = isHung,
                IsLoose = Night.Now.IsLoose(body) && !Woods.Holds(body) && (IsBefore(body) || !Minions.Now.Has(body) && !LastBlow.Now.Has(body)) && !Bride.Now.Has(body) && !GreatDoor.IsEnd && !GreatDoor.Now.IsOut(body), At = isHung ? NightTied.Now.SpotOf(body) : Crew.Now.At(body), IsLow = state.Crouched > 0.5f || Maid.Now.Has(body),
                Eye = size.Eye - (size.Tall - size.Low) * state.Crouched, Speed = new Vector3(state.Speed.x, 0f, state.Speed.z).magnitude,
                Loudness = Crew.Now.Loudness(body), HasLight = Tools.Now.IsLit(body), IsLaden = Bags.Now.IsLaden(body), IsRapt = Trips.Now.IsSafe(body),
                IsInDuct = Ducts.Now.Holds(body), HasWork = Chores.Now.HasWork(Crew.Now.At(body).Room),
            };
        }
        // Whoever left the game leaves his place too.
        for (int i = 0; i < Crew.Most; i++) if (IsHidden(i) && !prey[i].IsLoose) PullOut(i);
    }

    // ---- On every computer

    protected override void Update()
    {
        if (Decides) Decide();
        base.Update();
        Peek();
        if (Phase == NightPhase.Home) Look.Wash();
        ShowHiding();
        ShowTaking();
        HearTaking();
    }

    // The door of the bedroom only opens for the eye: for the rules it stays shut. On every computer, because he comes in sight by it.
    void Peek()
    {
        peeks = HunterActs.IsPeeking(State) && Phase is NightPhase.Out or NightPhase.Demon ? peeks + Time.deltaTime : 0f;
        float next = Mathf.MoveTowards(ajar, HunterActs.Ajar(peeks), Creaks * Time.deltaTime);
        if (next == ajar) return;
        ajar = next;
        House.Now.DoorOf(Night.Now.Bedroom, Night.Now.DoorOut).Ease(ajar);
        int hall = House.Now.Behind(Night.Now.Bedroom, Night.Now.DoorOut, out int port);
        House.Now.DoorOf(hall, port).Ease(ajar);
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
            HidePlace changed = castle.HideOf(now >= 0 ? now : was);
            if (!IsThrough(i)) changed.Swing();
            if (i != me || now >= 0 || Night.Now.IsTied(me)) continue;
            Mine.Seated = 0f;
            if (IsThrough(me))
            {
                Ducts.Now.Enter(changed.Back);
                continue;
            }
            Mine.Place(House.Now.World(castle.FrontOf(was)) + Vector3.up * 0.05f, Mine.transform.eulerAngles.y, 0f);
        }
        int opened = State.IsOpening ? State.Before : -1;
        if (opened != before && opened >= 0) castle.HideOf(opened).Swing();
        before = opened;
        // Still on his way in through the back.
        if (hidden[me] < 0 || Mine.Crawls != null) return;
        HidePlace place = castle.HideOf(hidden[me]);
        StayIn(place);
        // The click that brought him in is no click to go out.
        if (!wasIn || !Mine.HasControl) return;
        bool isLoose = place.Back != null && place.Back.IsLive;
        Mine.Tell($"{Prompts.Key(Do.Use)} Come out" + (isLoose ? $"   {Prompts.Key(Do.Back)} hold: Push the loose back" : ""));
        if (Keys.Down(Do.Use)) ComeOut();
        leansFor = isLoose && Keys.Held(Do.Back) ? leansFor + Time.deltaTime : 0f;
        if (leansFor == 0f) return;
        place.Back.Lean(leansFor / GivesAfter);
        if (leansFor < GivesAfter) return;
        leansFor = 0f;
        ComeOut(true);
    }

    bool IsThrough(int body) => (State.Through >> body & 1) != 0;

    // The eyes stay where the place has them, and the neck only goes so far.
    static void StayIn(HidePlace place)
    {
        Transform spot = place.transform;
        Vector3 eye = place.Kind == HideKind.Cupboard ? place.Eye.position : spot.position + Vector3.up * (place.Kind == HideKind.Low ? LowEye : Mine.EyeHeight);
        float ahead = spot.eulerAngles.y, aside = Mathf.DeltaAngle(ahead, Mine.transform.eulerAngles.y);
        Mine.Seated = eye.y - spot.position.y;
        Mine.Place(new Vector3(eye.x, spot.position.y, eye.z), ahead + Mathf.Clamp(aside, -NeckAside, NeckAside), Mathf.Clamp(Mine.State.Up, -NeckUp, NeckUp));
    }

    // He has whoever plays here, and not for the last time (that is up to LastBlow): the scare on this screen, which ends in black, and then Minions has him until it lets go or NightTied takes over.
    void ShowTaking()
    {
        if (HoldsMe && !isTaken && !IsKilling)
        {
            Trips.Now.Wake();
            (isTaken, Mine.HasControl) = (true, false);
            // From the stone bride he goes straight to a minion.
            if (HasMe || Minions.Now.IsWaiting(Crew.Now.Me)) ShowScare();
        }
        if (isTaken && !isScaring && HoldsMe) Mine.Tell("It takes you to a hook. " + (Night.Now.HasLooseFriend(Crew.Now.Me) ? "A friend with a horn, a broom or a flash can stop it" : "Work yourself loose there"));
        if (!isTaken || isScaring || HoldsMe) return;
        (isTaken, Mine.HasControl) = (false, true);
        if (!Night.Now.IsTied(Crew.Now.Me)) Mine.Seated = 0f;
    }

    void ShowScare()
    {
        isScaring = true;
        Look.gameObject.SetActive(true);
        Look.Become(Night.Now.Looks);
        Look.Scare(Crew.Now.View, () => { isScaring = false; ShowMine(true); });
        ShowMine(false);
    }

    // Only the drawing: what he holds falls out of his hands as always.
    void ShowMine(bool isSeen)
    {
        if (!isSeen)
        {
            Transform thing = Bags.Now.InHand(Crew.Now.Me);
            Renderer[] all = Mine.GetComponentsInChildren<Renderer>(true).Concat(walkers[Crew.Now.Me].GetComponentsInChildren<Renderer>(true)).Concat(thing == null ? new Renderer[0] : thing.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
            unseen = Array.FindAll(all, part => !part.forceRenderingOff);
        }
        foreach (Renderer part in unseen) if (part != null) part.forceRenderingOff = !isSeen;
    }

    // He has somebody else: one scream, out of the doorway that leads there, and who and where, as long as a friend can still do something.
    void HearTaking()
    {
        bool isTaking = State.Mood == HunterMood.Drags && !State.Kills && !HasMe;
        if (isTaking && !wasTaking) NetNotice.Show($"{NetPlayer.NameOf(State.Prey)} is caught in the {House.Now.Rooms[State.At.Room].Name.ToLowerInvariant()}! A horn or a flash makes the little one let go.");
        if (isTaking && !wasTaking && House.Now.Hear(State.At, out Vector3 from, out float length, out int shut))
            Mixer.Here.Play("Demon screams", from, Mathf.Min(Settings.JumpScares.IsOn ? 1f : ScreamCalm, Mathf.Lerp(ScreamOpen, 1f, Mixer.Here.Way(Crew.Now.View.transform.position, from).Behind) * ScreamHalves / (ScreamHalves + length + shut * ScreamDoor))).minDistance = ScreamNear;
        wasTaking = isTaking;
    }

    void LateUpdate()
    {
        for (int i = 0; i < Crew.Most; i++)
        {
            if (!IsHidden(i)) continue;
            Transform place = castle.HideOf(State.Hidden[i]).transform;
            HideKind kind = castle.HideOf(State.Hidden[i]).Kind;
            if (kind == HideKind.Low)
            {
                Lay(i, place.position - place.right * (Crew.Now.Bodies[i].EyeHeight / 2f - Seen.Curled / 2f), place.right);
                Seen.Curl(walkers[i], place.right);
            }
            else if (kind == HideKind.Cupboard && i != Crew.Now.Me && (Crew.Now.Bodies[i].transform.position - place.position).sqrMagnitude < AtHisPlace * AtHisPlace) Seen.PutIn(walkers[i], place.position, place.forward);
        }
        // In a blow it is a copy of him that everybody sees, see BlowDemon.
        // Before the night NightStare moves him, and during the scare he moves himself.
        if (isScaring || turn.IsOn || Phase is NightPhase.Locked or NightPhase.Stare || NightEyes.HasHim || LastDay.Now.IsUnderway) return;
        int cameFrom = wasIn;
        wasIn = State.Mood == HunterMood.Away ? -1 : State.At.Room;
        bool isSeen = State.Mood != HunterMood.Away && !LastBlow.Now.IsBusy && House.Now.IsPlaced(State.At.Room);
        if (Look.gameObject.activeSelf != isSeen) Look.gameObject.SetActive(isSeen);
        if (!isSeen)
        {
            isDrawn = false;
            acts.Forget();
            return;
        }
        Glide(cameFrom);
        Quaternion room = House.Now.Rooms[drawn.Room].transform.rotation, heading = room * Quaternion.Euler(0f, drawn.Turn, 0f);
        acts.Step(Time.deltaTime, State, House.Now.World(drawn), heading, Night.Now.Looks);
        lying = Mathf.MoveTowards(lying, State.Dazed > 0f ? 1f : 0f, Time.deltaTime / FallsOver);
        float down = Mathf.SmoothStep(0f, 1f, lying);
        Look.transform.SetPositionAndRotation(House.Now.World(drawn) + heading * Vector3.forward * acts.Ahead + Vector3.up * (LiesHigh * down), room * Quaternion.Euler(0f, drawn.Turn, 0f) * Quaternion.Euler(-Lies * down, 0f, 0f));
        Look.Become(Night.Now.Looks);
        Look.Room = House.Now.Rooms[drawn.Room].transform;
        Look.Move(room * glide + heading * Vector3.forward * acts.AheadRate, LooksAt(room), State.Mood == HunterMood.Drags ? HunterMood.Hunts : State.Mood, acts.Act);
    }

    // After Gait, that lets him stand.
    void Lay(int body, Vector3 head, Vector3 toFeet)
    {
        if (!Crew.Now.Bodies[body].gameObject.activeSelf) return;
        walkers[body].transform.SetPositionAndRotation(head + toFeet * Crew.Now.Bodies[body].EyeHeight + Vector3.up * BackHigh, Quaternion.LookRotation(toFeet) * Quaternion.Euler(-90f, 0f, 0f));
        Seen.Face(walkers[body], faces[body], Crew.Now.Bodies[body].Eye.rotation);
    }

    // In places of the room, so that it does not matter when the room itself is put elsewhere. He never jumps: when the line was gone for a moment he hurries after it.
    void Glide(int cameFrom)
    {
        RoomSpot to = State.At;
        if (isDrawn && drawn.Room != to.Room && House.Now.IsJoined(drawn.Room, to.Room))
        {
            Transform from = House.Now.Rooms[drawn.Room].transform, there = House.Now.Rooms[to.Room].transform;
            glide = there.InverseTransformDirection(from.TransformDirection(glide));
            drawn = new RoomSpot(to.Room, there.InverseTransformPoint(from.TransformPoint(drawn.At)), drawn.Turn + from.eulerAngles.y - there.eulerAngles.y);
        }
        if (!isDrawn || drawn.Room != to.Room) (drawn, glide, shoulders) = (EntersBy(to, cameFrom), Vector3.zero, 0f);
        isDrawn = true;
        drawn.At = Vector3.SmoothDamp(drawn.At, to.At, ref glide, Glides, CatchesUp);
        drawn.Turn = Mathf.SmoothDampAngle(drawn.Turn, to.Turn, ref shoulders, acts.Turns);
    }

    // Out of a room that does not stand here he comes through the door, also when the word of it was late.
    static RoomSpot EntersBy(RoomSpot to, int from)
    {
        if (from < 0 || from == to.Room) return to;
        for (int port = 0; port < House.Ports(to.Room); port++)
            if (House.Now.Behind(to.Room, port, out _) == from) return new RoomSpot(to.Room, House.Now.PortOf(to.Room, port).At, to.Turn);
        return to;
    }

    // In the scene view: yellow where he goes, red whom he sees, blue where he thinks somebody is.
    void OnDrawGizmos()
    {
        if (rules == null || State.Mood == HunterMood.Away || !House.Now.IsPlaced(State.At.Room)) return;
        Vector3 eye = House.Now.World(State.At) + Vector3.up * HeadHigh;
        if (rules.Aims(out RoomSpot goal)) Draw(goal, Color.yellow);
        for (int i = 0; i < Crew.Most; i++) if (rules.Knows(i, out RoomSpot at, out bool isSeen)) Draw(at, isSeen ? Color.red : Color.blue);

        void Draw(RoomSpot to, Color colour)
        {
            if (!House.Now.IsPlaced(to.Room)) return;
            Gizmos.color = colour;
            Gizmos.DrawLine(eye, House.Now.World(to));
            Gizmos.DrawWireSphere(House.Now.World(to), 0.3f);
        }
    }

    Vector3 LooksAt(Quaternion room)
    {
        if (State.Prey >= 0 && Crew.Now.Bodies[State.Prey].gameObject.activeSelf) return Crew.Now.Bodies[State.Prey].Eye.position;
        return House.Now.World(drawn) + room * Quaternion.Euler(0f, drawn.Turn, 0f) * Vector3.forward * 5f + Vector3.up * HeadHigh;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
