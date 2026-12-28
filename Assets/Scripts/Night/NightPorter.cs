using System;
using UnityEngine;

[Serializable]
public class PorterState
{
    // The night that he has told, or not yet.
    public int Night;
    public bool HasTold, IsHere;
    // Only goes up: every case that he got, and what the last one was worth, which kind it was and who brought it.
    public int Paid, With, Visits, Case, By;
    public ChoreGift Gift;
}

[Serializable]
public struct PorterAsk { public bool Tells; }

// The porter behind the desk in the great hall, left of the bedroom. At the beginning of a night he comes out of the floor, gives the tasks and goes back.
// After that he only comes when somebody brings him luggage of a dead guest. He looks what is in it, lets it down behind his desk, and then lays on the desk what it was worth. The pile: LuggagePile.
[DefaultExecutionOrder(28)]
public class NightPorter : Post<PorterState, PorterAsk>, IHandled
{
    // Metres from the desk.
    const float Near = 6f, Reach = 3.4f, TopHigh = 1.05f;
    // Seconds since he began to come or to go.
    const float Here = PorterMoves.Here, Gone = PorterMoves.Gone, Creeps = 1.6f;
    // Seconds after he told that he goes, and after how long nobody needs him for the tasks any more.
    const float GoesAfter = 7.5f, Lingers = 3f, TooLate = 60f;
    const float PortalWide = 1.7f, CaseWide = 2.4f, Bright = 9f;

    public static NightPorter Now { get; private set; }

    // By the scene builder.
    public Transform Figure, Portal;
    public Light Glow;
    public Collider Touch;
    public Renderer Desk;

    PorterBody body;
    PorterMoves moves;
    Transform ring, hole;
    // What he has in his hands now.
    Transform held;
    bool isShown, isHeard, hadTold, isPointing;
    float since = 99f, sincePaid = 99f, sinceTold = 99f, sinceWanted = 99f, waits, rattles;
    int paid = -1;

    protected override string Line => "porter";

    static bool IsNight => Night.Now.State.Phase is NightPhase.Out or NightPhase.Demon && !LastDay.Now.IsUnderway;
    public bool IsWanted => Bags.Now.Has(Me, Good.Proof);
    bool Owes => Chores.Now.State.Owed.Count > 0;
    // The last case does not stand with the others yet.
    public bool IsBringing => sincePaid < PorterMoves.StandsAt(State.Paid) || KnowsAll && isHeard && paid != State.Paid;
    public void Says(string words, float seconds) { if (Crew.Now.At(Me).Room == NightRing.Hall) Tell(words, seconds); }
    float Given => PorterMoves.GivenAt(State.Paid);
    float Rested => PorterMoves.RestedAt(State.Paid);
    bool IsReady => State.IsHere && since > Here && sincePaid > Rested;

    void Awake()
    {
        Now = this;
        body = new PorterBody(Figure);
        moves = new PorterMoves(body);
        (ring, hole) = (Portal.Find("Ring"), Portal.Find("Hole"));
        Figure.gameObject.SetActive(false);
        Portal.gameObject.SetActive(false);
        Glow.enabled = false;
    }

    void Start() => House.MarkLamp(Glow, NightRing.Hall);

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // In his arms, or in the sack on his back.
    static BagThing LuggageOf(int body) => Bags.Now.State.Things.Find(t => t.What == Good.Proof && t.Body == body);

    // ---- What can be done

    public string PromptOf(int handle) => !IsReady ? "" : !State.HasTold ? "Ask what has to be done tonight" : IsWanted ? $"Give him the {LuggageKinds.All[LuggageOf(Me).Extra].Name}" : "";
    public bool IsHeldAt(int handle) => false;
    public void LetGo(int handle) { }
    public void Use(int handle) => Ask(new PorterAsk { Tells = !State.HasTold });

    // ---- Where it is decided

    protected override void Judge(PorterAsk ask, int who)
    {
        if (!IsReady || Owes || !Chores.CanWork(who) || Far(who) > Reach) return;
        if (ask.Tells)
        {
            if (!State.HasTold) HasTold();
            return;
        }
        BagThing proof = LuggageOf(who);
        if (proof == null) return;
        LoosePart owed = Chores.Now.TakeProof(proof);
        (State.Paid, State.Gift, State.With, State.Case, State.By) = (State.Paid + 1, owed.Gift, owed.With, proof.Extra, who);
        // Decide comes before Update sees that he was paid.
        sincePaid = 0f;
        Changed();
    }

    void HasTold()
    {
        (State.HasTold, sinceTold) = (true, State.IsHere ? 0f : sinceTold);
        Changed();
    }

    float Far(int who)
    {
        RoomSpot at = Crew.Now.At(who);
        if (at.Room != NightRing.Hall) return float.PositiveInfinity;
        Vector3 off = at.At - House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(transform.position);
        return new Vector2(off.x, off.z).magnitude;
    }

    float Nearest(bool withProof)
    {
        float near = float.PositiveInfinity;
        foreach (int who in Crew.Now.Playing) if (Chores.CanWork(who) && (!withProof || Bags.Now.Has(who, Good.Proof))) near = Mathf.Min(near, Far(who));
        return near;
    }

    void Decide()
    {
        if (State.Night != Chores.Now.State.Night)
        {
            (State.Night, State.HasTold, waits) = (Chores.Now.State.Night, false, 0f);
            Changed();
        }
        float near = Nearest(false);
        if (!State.HasTold && IsNight)
        {
            waits += Time.deltaTime;
            // Whoever walks past him finds them on the board by himself.
            if (waits > TooLate || Night.Now.IsLastDay) HasTold();
        }
        if (Nearest(true) < Near) sinceWanted = 0f;
        if (Owes && sincePaid > Given) Chores.Now.Give(Chores.Now.State.Owed[0], Free());
        bool isWanted = IsNight && (State.HasTold ? sinceTold < GoesAfter || sinceWanted < Lingers || sincePaid < Rested + Lingers || Owes : State.IsHere || near < float.PositiveInfinity && !NightWords.Now.HasTitle);
        if (isWanted == State.IsHere || since < (State.IsHere ? Here : Gone)) return;
        State.IsHere = isWanted;
        if (isWanted) State.Visits++;
        Changed();
    }

    // On the desk, or before it when something is there already.
    RoomSpot Free()
    {
        Transform hall = House.Now.Rooms[NightRing.Hall].transform;
        RoomSpot At(Vector3 place) => new RoomSpot(NightRing.Hall, hall.InverseTransformPoint(transform.TransformPoint(place)), transform.eulerAngles.y - hall.eulerAngles.y);
        RoomSpot desk = At(new Vector3(-0.85f, TopHigh, 0.05f));
        return Bags.Now.State.Things.Exists(t => !t.IsCarried && t.At.Room == NightRing.Hall && (t.At.At - desk.At).sqrMagnitude < 0.16f) ? At(new Vector3(-0.85f + 0.7f * (State.Paid % 3), 0f, 0.95f)) : desk;
    }

    // ---- Every computer

    protected override void Update()
    {
        base.Update();
        float delta = Time.deltaTime;
        (sinceTold, sinceWanted, sincePaid) = (sinceTold + delta, sinceWanted + delta, sincePaid + delta);
        if (Decides) Decide();
        if (!isHeard && KnowsAll) (isHeard, isShown, hadTold, paid) = (true, State.IsHere, State.HasTold, State.Paid);
        if (!isHeard) return;
        if (isShown != State.IsHere) (isShown, since) = (State.IsHere, 0f);
        if (paid != State.Paid)
        {
            (paid, sincePaid) = (State.Paid, 0f);
            Receive();
        }
        float was = since, wasPaid = sincePaid - delta;
        since += delta;
        if (!hadTold && State.HasTold && State.IsHere) (sinceTold, isPointing) = (0f, true);
        if (!hadTold && State.HasTold && State.IsHere && Crew.Now.At(Me).Room == NightRing.Hall) Tell("My guests want to leave. So do you. Your work is on the board", 5f);
        hadTold = State.HasTold;
        isPointing &= State.IsHere;
        bool isPlaced = House.Now.IsPlaced(NightRing.Hall), isThere = State.IsHere || since < Gone;
        if (Figure.gameObject.activeSelf != isThere) Figure.gameObject.SetActive(isThere);
        if (held != null) held.gameObject.SetActive(isPlaced && moves.HasCase);
        Touch.enabled = IsReady && (IsWanted || !State.HasTold);
        ShowPortal(isThere);
        if (!isThere) return;
        Pose(delta);
        if (wasPaid < 1f && sincePaid >= 1f) Says(LuggageKinds.All[State.Case].Owner, PorterMoves.BelowAt(State.Paid));
        if (isPlaced) Hear(was, wasPaid, delta);
        if (wasPaid < Given && sincePaid >= Given && (State.Gift is ChoreGift.Door or ChoreGift.Calm || Crew.Now.At(Me).Room == NightRing.Hall)) Tell(ChoreWords.Got(State.Gift, State.With), 5f);
    }

    static float Smooth(float from, float to, float now) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, now));

    void ShowPortal(bool isThere)
    {
        // Wider for a case.
        float below = PorterMoves.BelowAt(State.Paid), luggage = Smooth(below - 1.6f, below - 1f, sincePaid) * (1f - Smooth(below, below + 0.4f, sincePaid));
        float open = !isThere ? 0f : State.IsHere ? Smooth(0f, 0.5f, since) * (1f - Smooth(3f, 3.4f, since)) : Smooth(0.2f, 0.7f, since) * (1f - Smooth(3f, 3.4f, since));
        open = Mathf.Max(open, isThere ? luggage : 0f);
        if (Portal.gameObject.activeSelf != open > 0f) Portal.gameObject.SetActive(open > 0f);
        (Glow.enabled, Glow.intensity) = (open > 0f, Bright * open * (0.7f + 0.3f * Mathf.PerlinNoise1D(Time.time * 9f)));
        if (open == 0f) return;
        Portal.localScale = Vector3.one * ((luggage > 0f ? CaseWide : PortalWide) * open);
        ring.localRotation = Quaternion.Euler(0f, 0f, Time.time * 140f);
        hole.localRotation = Quaternion.Euler(0f, 0f, Time.time * -90f);
    }

    // Out of the arms of whoever gave it.
    void Receive()
    {
        if (held != null) Destroy(held.gameObject);
        moves.Case = LuggageKinds.All[State.Case];
        Vector3 giver = transform.InverseTransformPoint(Crew.Now.Bodies[State.By].transform.position), way = new Vector3(-giver.x, 0f, -giver.z).normalized;
        moves.From = giver + way * 0.45f + Vector3.up * 1.15f;
        held = Instantiate(LuggagePile.Now.Kinds[State.Case], transform).transform;
        held.SetLocalPositionAndRotation(moves.From + Vector3.down * moves.Case.Size.y / 2f, Quaternion.identity);
        House.Mark(held, NightRing.Hall);
    }

    void Pose(float delta)
    {
        Camera view = Crew.Now.View;
        Vector3 eye = view.transform.position, toHead = body.Head.position - eye;
        // He comes nearer when nobody who plays here looks, and never goes back while he is looked at.
        bool isSeen = Vector3.Angle(view.transform.forward, toHead) < view.fieldOfView * 0.75f;
        if (State.IsHere && !isSeen && since > Here) moves.Nearer = Mathf.MoveTowards(moves.Nearer, toHead.magnitude < Near ? 1f : 0f, delta / Creeps);
        if (!State.IsHere) moves.Nearer = Mathf.MoveTowards(moves.Nearer, 0f, delta);
        moves.Wants = Mathf.MoveTowards(moves.Wants, State.IsHere && (IsReady && Nearest(true) < Reach + 0.6f || sincePaid < Rested) ? 1f : 0f, delta * 1.8f);
        (moves.IsHere, moves.Visit, moves.Paid, moves.Gift, moves.Since, moves.SincePaid, moves.SinceTold, moves.Now, moves.Eye) = (State.IsHere, State.Visits, State.Paid, State.Gift, since, sincePaid, isPointing ? sinceTold : 99f, Time.time, eye);
        moves.Pose(delta);
        body.Swing(delta);
        if (held == null) return;
        if (moves.HasCase) held.SetLocalPositionAndRotation(moves.CaseAt, moves.CaseTurn);
        else Destroy(held.gameObject);
    }

    // His keys, with everything he does, and very softly when he only stands there. Coming and going have a wave of their own.
    void Rattle(float delta)
    {
        rattles += delta * (0.2f + 1.7f * body.Stir);
        if (rattles < 1f) return;
        rattles = UnityEngine.Random.Range(-0.35f, 0.1f);
        float loud = Mathf.InverseLerp(0.15f, 1.1f, body.Stir);
        Mixer.Here.Play(loud > 0.45f ? "Porter keys loud" : "Porter keys soft", body.Head.position + Vector3.down * 0.6f, Mathf.Lerp(0.3f, 0.6f, loud));
    }

    void Hear(float was, float wasPaid, float delta)
    {
        void At(bool isNow, string name, Vector3 place, float loud)
        {
            if (isNow) Mixer.Here.Play(name, place, loud);
        }
        bool Passes(float at) => was <= at && since > at;
        bool Then(float at) => wasPaid <= at && sincePaid > at;
        bool Tells(float at) => isPointing && sinceTold - delta <= at && sinceTold > at;
        Vector3 desk = transform.TransformPoint(new Vector3(0f, TopHigh, -0.3f));
        if (State.IsHere)
        {
            At(Passes(0f), "Portal opens", Portal.position, 0.9f);
            At(Passes(0.4f), "Porter rises", desk, 0.8f);
            At(Passes(moves.Lands(0)) || Passes(moves.Lands(1)), "Porter leans", desk, 0.8f);
            At(Passes(moves.Rings ? 2.55f : 1.75f), "Porter keys wave", body.Head.position, 0.7f);
            At(!moves.Rings && Passes(2.98f), "Porter turns", body.Head.position, 0.8f);
            At(Passes(3.05f), "Portal shuts", Portal.position, 0.7f);
            At(Passes(moves.Rings ? PorterMoves.RingsAt : 3.45f), "Little bell", desk, 0.8f);
            if (since > Here)
            {
                Rattle(delta);
                float near = Mathf.InverseLerp(Near, 1.5f, (Crew.Now.View.transform.position - body.Head.position).magnitude);
                if (near > 0f) Mixer.Here.Keep("Porter breath", body.Head, 0.6f * near);
            }
        }
        else
        {
            At(Passes(0.05f), "Porter turns", body.Head.position, 0.8f);
            At(Passes(0.25f), "Portal opens", Portal.position, 0.8f);
            At(Passes(0.8f), "Porter sinks", desk, 0.8f);
            At(Passes(moves.Leaves(0)) || Passes(moves.Leaves(1)), "Porter leans", desk, 0.6f);
            At(Passes(3f), "Portal shuts", Portal.position, 0.9f);
        }
        float below = PorterMoves.BelowAt(State.Paid);
        LuggageKind kind = LuggageKinds.All[State.Case];
        At(Then(0.12f), "Porter takes", desk, 0.6f);
        At(Then(0.6f) || Then(PorterMoves.LooksUntil(State.Paid) + 0.33f), "Wood knock", desk, 0.6f);
        // It answers when it is shaken, and otherwise while he listens.
        At(Then(PorterMoves.ShakesAt(State.Paid)) || Then(PorterMoves.ShakesAt(State.Paid) + 0.5f), "Cage rattles", desk, 0.5f);
        At(Then(1.3f), kind.Sound, desk, kind.Loud);
        At(Then(PorterMoves.SmellsAt(State.Paid)), "Porter sniffs", body.Head.position, 0.8f);
        At(Then(below - 1.6f), "Portal opens", Portal.position, 0.8f);
        At(Then(below), "Portal shuts", Portal.position, 0.7f);
        At(State.Gift == ChoreGift.Coins && Then(Given - 0.2f), "Porter gives coins", desk, 0.8f);
        At(State.Gift == ChoreGift.Door && Then(Given - 0.6f), "Porter gives a door", desk, 0.8f);
        At(State.Gift == ChoreGift.Calm && Then(Given - 0.9f), "Porter gives calm", body.Head.position, 0.7f);
        At(State.Gift == ChoreGift.Part && Then(Given - 0.1f), "Porter gives a part", desk, 0.8f);
        At(Tells(0f), "Porter hums", body.Head.position, 0.7f);
        At(Tells(0.3f), "Porter points", body.Head.position, 0.7f);
    }
}
