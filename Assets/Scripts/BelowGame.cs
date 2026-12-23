using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct BelowAsk
{
    public BelowUse Use;
}

// Runs the rules on the computer that decides, keeps both computers the same, and holds whoever hangs or lies somewhere.
// After the players and the partner have moved.
[DefaultExecutionOrder(5)]
public class BelowGame : Post<BelowState, BelowAsk>, IBelowWorld
{
    const float HungTop = 2.95f, AboveBed = 0.3f, Resync = 2f, TrapRest = 2f;

    public Below Story;
    // In the order of Bodies: the big one, the thin one.
    public Hurt[] Hurts;
    public OwnBody[] Own;
    // The points of the rail, at its own height.
    public Vector3[] Rail;
    // On the bed of the rack, where the hips are, z towards the feet.
    public Transform Bed;

    public BelowRules Rules { get; private set; }
    // Goes up when everything is new at once, so that nobody shows it as if it just happened.
    public int Beginnings { get; private set; }

    readonly int[] frees = new int[2];
    readonly bool[] wasBound = new bool[2];
    readonly List<Vector3> way = new List<Vector3>();
    int mark, hints, led = -1, ledBody;
    float untilSync, untilTrap, untilLook, untilCall, sinceLed, railLong;

    protected override string Line => "below";

    // Asked by the things on this screen.
    public string Prompt(BelowUse use)
    {
        (string words, bool can) = BelowLook.See(State, use, Me, Stage.Me.transform.position, IsAlone);
        return can || words == "" || Prompts.IsRefusal(words) ? words : Prompts.No(words);
    }

    public void Touch(BelowUse use) => Ask(new BelowAsk { Use = use });

    protected override void Judge(BelowAsk ask, int body) => Rules?.Use(ask.Use, body);

    void Awake() => railLong = BelowLook.Length(Rail);

    void Start()
    {
        Tune.Slider("Below/Host/Walks", () => BelowRules.HostWalk, v => BelowRules.HostWalk = v, 0.2f, 4f);
        Tune.Slider("Below/Host/Sees as far as (m)", () => BelowRules.SeesFar, v => BelowRules.SeesFar = v, 1f, 20f);
        Tune.Slider("Below/Host/Half of what he sees", () => BelowRules.SeesHalf, v => BelowRules.SeesHalf = v, 10f, 120f);
        Tune.Slider("Below/Host/Notices close by in (s)", () => BelowRules.NoticeNear, v => BelowRules.NoticeNear = v, 0.1f, 5f);
        Tune.Slider("Below/Host/Notices far away in (s)", () => BelowRules.NoticeFar, v => BelowRules.NoticeFar = v, 0.1f, 15f);
        Tune.Slider("Below/Host/Stares for (s)", () => BelowRules.StareSeconds, v => BelowRules.StareSeconds = v, 0f, 6f);
        Tune.Slider("Below/Host/Milder after every catch", () => BelowRules.Mercy, v => BelowRules.Mercy = v, 0.2f, 1f);
        Tune.Slider("Below/Host/You hear him come for (s)", () => BelowRules.ComingSeconds, v => BelowRules.ComingSeconds = v, 0f, 15f);
        Tune.Slider("Below/Rail/Speed", () => BelowLook.RailSpeed, v => BelowLook.RailSpeed = v, 0f, 1.5f);
        Tune.Slider("Below/Rail/Hangs for (s)", () => BelowRules.RailSeconds, v => BelowRules.RailSeconds = v, 5f, 180f);
        Tune.Slider("Below/Rack/Stretched for (s)", () => BelowRules.RackSeconds, v => BelowRules.RackSeconds = v, 5f, 180f);
        Tune.Slider("Below/Levers/First creeps back after (s)", () => BelowRules.CreepFirst, v => BelowRules.CreepFirst = v, 0.2f, 10f);
        Tune.Slider("Below/Levers/Second creeps back after (s)", () => BelowRules.CreepSecond, v => BelowRules.CreepSecond = v, 0.2f, 10f);
        Tune.Slider("Below/Levers/Press comes down in (s)", () => BelowLook.PressSeconds, v => BelowLook.PressSeconds = v, 2f, 30f);
        Tune.Slider("Below/First hint after (s)", () => BelowRules.HintSeconds, v => BelowRules.HintSeconds = v, 5f, 180f);
        Tune.Text("Below/Now", () => $"{State.Step}, he does {State.Work}, alarm {State.Alarm}, key {State.HasKey}, cleaver {State.CleaverBy}", this);
    }

    // Everybody can walk now.
    public void Begin()
    {
        Rules = new BelowRules(this, Rail, Environment.TickCount);
        State = Rules.Now;
        Changed();
    }

    public void Jump(BelowStep step)
    {
        Rules = BelowRules.At(step, this, Rail, Environment.TickCount, State);
        State = Rules.Now;
        Changed();
    }

    protected override void Heard(BelowState before)
    {
        if (before != null) return;
        for (int i = 0; i < 2; i++) frees[i] = State.Bound[i].Frees;
        hints = State.Hint;
        Beginnings++;
    }

    // ---- What the rules want to know and do

    public bool IsClear(Vector3 from, Vector3 to) => !Physics.Linecast(from, to, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController;

    public void Say(string what)
    {
        Story.Tell(what);
        if (what != "caught") return;
        for (int i = 0; i < 2; i++) if (Rules.Noticed[i] >= 1f) Moments.Tell(Moment.Caught, Stage.Bodies[i].Who);
    }

    public void Blink() => Story.Blink();

    public void Harm(int body) => Hurts[body].Harm(1);

    // ---- Every frame

    protected override void Update()
    {
        base.Update();
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        if (Rules != null) Decide(delta);
        else if (!Decides) BelowLook.Drift(State, delta);
        for (int i = 0; i < 2; i++) Hold(i);
        Traps(delta);
        if (State.Hint == hints) return;
        hints = State.Hint;
        Tell(BelowLook.HintOf(State, Me), 6f);
    }

    void Decide(float delta)
    {
        int other = 1 - Me;
        // Alone you are always the one who can still walk.
        if (IsAlone && !IsUp(Me) && IsUp(other))
        {
            Stage.Partner.Change();
            // Everybody else hears it in the next frame.
            return;
        }
        Rules.Step(Read(0), Read(1), IsAlone ? other : -1, delta);
        if (IsAlone) Lead(Stage.Bodies[other], delta);
        untilSync -= delta;
        int now = Mark();
        if (now == mark && untilSync > 0f) return;
        (mark, untilSync) = (now, Resync);
        Changed();
    }

    bool IsUp(int body) => State.Bound[body].By == BelowHold.None && Hurts[body].CanStand;

    BelowBody Read(int body)
    {
        Player player = Stage.Bodies[body];
        return new BelowBody { Place = player.transform.position, Speed = player.Speed.magnitude, Voice = Talk.Loudness(player.Who), IsLow = player.Crouched > 0.5f, CanStand = Hurts[body].CanStand };
    }

    // Different as soon as something is different that the other computer cannot work out.
    int Mark()
    {
        BelowState s = State;
        int all = 17;
        void Add(int value) => all = all * 31 + value;
        Add((int)s.Step);
        Add((s.HasKey ? 1 : 0) | (s.IsShutIn ? 2 : 0) | (s.IsOccupied ? 4 : 0) | (s.IsLidShut ? 8 : 0) | (s.IsPulledA ? 16 : 0) | (s.IsPulledB ? 32 : 0) | (s.IsPlateDown ? 64 : 0) | (s.IsComing ? 128 : 0));
        Add(s.CleaverBy);
        Add(s.ColdBy);
        Add((int)s.Work);
        Add(s.Alarm);
        Add(s.Rings);
        Add(s.DeskRings);
        Add(s.Rattles);
        Add(s.Cuts);
        Add(s.Crushes);
        Add(s.Stretches);
        Add(s.Hint);
        Add(s.Clunks);
        foreach (BelowBound bound in s.Bound)
        {
            Add((int)bound.By);
            Add(bound.Straps);
            Add(bound.Hook);
            Add(bound.Frees);
        }
        return all;
    }

    // The body of the computer: to its half of the work, or around the corner back to you.
    void Lead(Player body, float delta)
    {
        Vector3 me = body.transform.position, you = Stage.Me.transform.position;
        (untilLook, sinceLed) = (untilLook - delta, sinceLed + delta);
        // Tab was pressed: the other body knows nothing of this way.
        if (ledBody != 1 - Me) (ledBody, led, untilLook, Stage.Partner.Errand) = (1 - Me, -1, 0f, null);
        if (untilLook <= 0f)
        {
            untilLook = 0.4f;
            bool isLost = Rules.Errand < 0 && (Vector3.Distance(me, you) > 4f || !IsClear(me + Vector3.up * 0.7f, you + Vector3.up * 0.7f));
            int goal = !IsUp(1 - Me) ? -1 : Rules.Errand >= 0 ? Rules.Errand : isLost ? BelowMap.Nearest(you) : -1;
            // Now and then again, for whoever was pushed aside.
            if (goal != led || sinceLed > 3f)
            {
                (led, sinceLed) = (goal, 0f);
                if (goal >= 0) BelowMap.Find(me, goal, way);
                Stage.Partner.Errand = goal >= 0 ? way : null;
            }
        }
        CallBlade(delta);
    }

    // The big one does not see it. The thin one of the computer does.
    void CallBlade(float delta)
    {
        untilCall -= delta;
        Vector3 at = Stage.Me.transform.position;
        if (Me != BelowLook.Big || untilCall > 0f || State.Step < BelowStep.First || BelowLook.Flat(at, BelowMap.Places[BelowMap.BladeFrom]) > 1f && BelowLook.Flat(at, BelowMap.Places[BelowMap.BladeTo]) > 1f) return;
        // From just after it has passed.
        float before = BelowLook.BladeAngle(State.Clock - 0.45f), now = BelowLook.BladeAngle(State.Clock - 0.35f);
        if (before * now > 0f) return;
        untilCall = 2f;
        Story.Tell("now");
    }

    // ---- The bodies of this computer

    bool IsMine(int body) => body == Me || IsAlone;

    void Hold(int body)
    {
        BelowBound bound = State.Bound[body];
        Player player = Stage.Bodies[body];
        bool isBound = bound.By != BelowHold.None;
        if (bound.Frees != frees[body])
        {
            frees[body] = bound.Frees;
            if (IsMine(body)) player.Place(bound.FreeAt, player.transform.eulerAngles.y, 0f);
        }
        if (isBound != wasBound[body])
        {
            wasBound[body] = isBound;
            Own[body].Gait.enabled = Hurts[body].CanStand && bound.By != BelowHold.Rack;
            // Face up, to the feet.
            if (bound.By == BelowHold.Rack && IsMine(body)) player.Place(Bed.position, Bed.eulerAngles.y, 50f);
        }
        if (!isBound || !IsMine(body)) return;
        // Not on it, or his feet would be heard walking.
        Vector3 place = Bed.position + Vector3.up * AboveBed;
        if (bound.By == BelowHold.Rail)
        {
            place = BelowLook.HookAt(Rail, railLong, bound.Hook, State.Clock, out _);
            place.y = HungTop - player.Physique.Tall;
        }
        player.Place(place, player.transform.eulerAngles.y, player.State.Up);
    }

    // After Gait and Hurt, which have put the eye where it is for somebody who stands.
    void LateUpdate()
    {
        for (int i = 0; i < 2; i++) if (State.Bound[i].By == BelowHold.Rack) Lie(i);
    }

    // On the back, with the arms above the head.
    void Lie(int body)
    {
        Walker walker = Own[body].Gait.Walker;
        Vector3 feet = Bed.forward, side = Vector3.Cross(feet, Vector3.up), hips = Bed.position;
        Quaternion lying = Quaternion.LookRotation(Vector3.up, -feet);
        float stretch = 1f - State.Bound[body].Left / BelowRules.RackSeconds;
        walker.transform.SetPositionAndRotation(hips, lying);
        walker.Body.SetPositionAndRotation(hips, lying);
        for (int i = 0; i < 2; i++)
        {
            float left = i == 0 ? -1f : 1f;
            Vector3 across = lying * Vector3.right * left;
            walker.Legs[i].Reach(hips + feet * (1.05f + stretch * 0.1f) + across * 0.16f, Vector3.up, Vector3.up);
            walker.Legs[i].End.rotation = lying;
            walker.Arms[i].Reach(walker.Arms[i].Upper.position - feet * 0.9f + across * 0.12f, Vector3.up, Vector3.up);
        }
        walker.Head.rotation = lying;
        Player player = Stage.Bodies[body];
        player.Eye.position = walker.Head.position + Vector3.up * 0.16f - feet * 0.1f;
    }

    // Only the computer that plays a body knows exactly where it is. The body of the computer knows the machines.
    void Traps(float delta)
    {
        untilTrap -= delta;
        Player me = Stage.Me;
        if (untilTrap > 0f || !me.HasControl || !IsUp(Me)) return;
        Vector3 at = me.transform.position;
        float tall = Mathf.Lerp(me.Physique.Tall, me.Physique.Low, me.Crouched);
        if (BelowLook.IsStruck(State.Clock, at, me.Physique.Radius))
        {
            untilTrap = TrapRest;
            float middle = BelowMap.Places[BelowMap.BladeFrom].z + BelowMap.Places[BelowMap.BladeTo].z;
            me.Nudge(Vector3.forward * (at.z * 2f > middle ? 3.5f : -3.5f));
            Touch(BelowUse.Struck);
        }
        else if (BelowLook.IsCrushed(State, at, tall))
        {
            untilTrap = TrapRest;
            me.Place(BelowMap.Places[BelowMap.Alcove], 0f, 10f);
            Touch(BelowUse.Crushed);
        }
    }
}
