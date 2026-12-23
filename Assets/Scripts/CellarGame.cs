using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct CellarAsk
{
    public CellarUse Use;
}

// Runs the rules on the computer that decides, keeps both computers the same, and leads the body of the computer. After the players have moved.
[DefaultExecutionOrder(5)]
public class CellarGame : Post<CellarState, CellarAsk>, ICellarWorld
{
    const float Resync = 2f, ClimbSeconds = 0.5f, Crumb = 0.6f, LostSeconds = 5f, Jump = 1.5f;
    const int Crumbs = 24;

    public CellarStory Story;
    // On the paper of the old guest book.
    public Transform Book;

    public CellarRules Rules { get; private set; }
    // Goes up when everything is new at once, so that nobody shows it as if it just happened.
    public int Beginnings { get; private set; }

    readonly List<Vector3> way = new List<Vector3>(), crumbs = new List<Vector3>();
    int mark, hints, led = -1;
    float untilSync, untilLook, sinceLed, working, lost;
    Player climbing;

    protected override string Line => "cellar";

    public static Player Mine => Stage.Me;
    public static Player OfBody(int body) => Stage.Bodies[body];
    public static int MyBody => Me;
    public static bool PlaysAlone => IsAlone;

    // Asked by the things on this screen.
    public string Prompt(CellarUse use) => CellarRules.Prompt(State, use, Me, Stage.Me.transform.position, Stage.Other.transform.position, IsAlone);

    public void Touch(CellarUse use)
    {
        if (use == CellarUse.Crate && State.Crate >= 1f)
        {
            if (climbing == null && Stage.Me.transform.position.y < CellarRules.OnTop) StartCoroutine(Climb(Stage.Me, Top));
        }
        else Ask(new CellarAsk { Use = use });
    }

    protected override void Judge(CellarAsk ask, int body) => Rules?.Use(ask.Use, body);

    void Start()
    {
        Tune.Slider("Cellar/Nobody speaks for (s)", () => CellarRules.SilenceSeconds, v => CellarRules.SilenceSeconds = v, 0f, 120f);
        Tune.Slider("Cellar/Squeeze within (s)", () => CellarRules.TogetherSeconds, v => CellarRules.TogetherSeconds = v, 0.2f, 5f);
        Tune.Slider("Cellar/Reads for (s)", () => CellarRules.ReadSeconds, v => CellarRules.ReadSeconds = v, 0f, 20f);
        Tune.Slider("Cellar/First hint after (s)", () => CellarRules.HintSeconds, v => CellarRules.HintSeconds = v, 5f, 180f);
        Tune.Slider("Cellar/Next hint after (s)", () => CellarRules.HintAgain, v => CellarRules.HintAgain = v, 5f, 180f);
        Tune.Slider("Cellar/Gerald/Flies in (s)", () => CellarRules.ComesSeconds, v => CellarRules.ComesSeconds = v, 1f, 12f);
        Tune.Slider("Cellar/Gerald/Sighs (s)", () => CellarRules.SighSeconds, v => CellarRules.SighSeconds = v, 0.5f, 8f);
        Tune.Slider("Cellar/Gerald/Is called after (s)", () => CellarRules.BarsSeconds, v => CellarRules.BarsSeconds = v, 0f, 30f);
        Tune.Slider("Cellar/Gerald/Listens (s)", () => CellarRules.ListenSeconds, v => CellarRules.ListenSeconds = v, 1f, 20f);
        Tune.Slider("Cellar/Gerald/Flies out (s)", () => CellarRules.LeavesSeconds, v => CellarRules.LeavesSeconds = v, 1f, 12f);
        Tune.Text("Cellar/Now", () => $"{State.Step}, crate {State.Crate:0.0}, lamp {State.LampBy}, left {State.Lefts}, Gerald {State.Gerald} at {State.GeraldAt + 1}", this);
    }

    public void Begin(CellarStep step)
    {
        Rules = step == CellarStep.Silence ? new CellarRules(this) : CellarRules.At(step, this);
        State = Rules.Now;
        StopAllCoroutines();
        (climbing, led, hints) = (null, -1, 0);
        crumbs.Clear();
        Beginnings++;
        Changed();
    }

    protected override void Heard(CellarState before)
    {
        if (before != null && before.Step <= State.Step) return;
        hints = State.Hints;
        Beginnings++;
    }

    // ---- What the rules want to know and do

    public void Say(string what) => Story.Tell(what);

    public bool IsQuiet => Story.IsQuiet;

    public bool IsBookUnseen
    {
        get
        {
            foreach (Player player in Stage.Bodies)
            {
                Vector3 way = Book.position - player.Eye.position;
                if (way.magnitude < 7f && Vector3.Angle(player.Eye.forward, way) < 60f) return false;
            }
            return true;
        }
    }

    // ---- Every frame

    protected override void Update()
    {
        base.Update();
        float delta = Time.deltaTime;
        if (Rules != null && delta > 0f) Decide(delta);
        if (State.Hints == hints) return;
        hints = State.Hints;
        string hint = CellarRules.HintOf(State, Me);
        if (hint != "") Tell(hint, 6f);
    }

    void Decide(float delta)
    {
        int other = 1 - Me;
        Rules.Step(Stage.Bodies[0].transform.position, Stage.Bodies[1].transform.position, IsAlone ? other : -1, delta);
        if (IsAlone) Lead(Stage.Bodies[other], other, delta);
        untilSync -= delta;
        int now = Mark();
        if (now == mark && untilSync > 0f) return;
        (mark, untilSync) = (now, Resync);
        Changed();
    }

    int Mark()
    {
        CellarState s = State;
        int all = 17;
        void Add(int value) => all = all * 31 + value;
        Add((int)s.Step);
        Add(Mathf.RoundToInt(s.Crate * 100f));
        Add((s.HasTongs ? 1 : 0) | (s.IsLockCut ? 2 : 0) | (s.IsCaseOpen ? 4 : 0) | (s.IsLeverPulled ? 8 : 0) | (s.IsBookShut ? 16 : 0) | (s.IsRead ? 32 : 0));
        Add(s.SqueezedBy);
        Add(s.LampBy);
        Add(s.Written);
        Add(s.Lefts);
        Add(s.Tugged);
        Add(s.Squeezes);
        Add(s.Flights);
        Add(s.Hints);
        Add(s.Pulls[0]);
        Add(s.Pulls[1]);
        return all;
    }

    // ---- The body of the computer

    void Lead(Player body, int who, float delta)
    {
        Remember(Stage.Me.transform.position);
        Vector3 me = body.transform.position, you = Stage.Me.transform.position;
        CellarErrand errand = Rules.Errand;
        if (climbing == body) return;
        if (errand == CellarErrand.None) working = 0f;
        else if (CellarMap.Flat(me, CellarMap.Places[CellarRules.PlaceOf(errand)]) < 0.45f)
        {
            working += delta;
            if (working > 0.6f) Work(errand, body, who);
        }
        untilLook -= delta;
        sinceLed += delta;
        if (untilLook > 0f) return;
        bool isSeen = IsClear(me, you);
        lost = isSeen && Vector3.Distance(me, you) < 9f ? 0f : lost + 0.4f;
        untilLook = 0.4f;
        if (CellarMap.TunnelOf(me) >= 0 || CellarMap.TunnelOf(you) >= 0 && CellarMap.Flat(me, CellarMap.Places[CellarMap.Passage]) < 1f)
        {
            (Stage.Partner.Errand, led) = (null, -1);
            if (lost > LostSeconds) Fetch(body);
            return;
        }
        int goal = errand != CellarErrand.None ? CellarRules.PlaceOf(errand) : isSeen && Vector3.Distance(me, you) < 4f ? -1 : CellarMap.TunnelOf(you) >= 0 ? CellarMap.Passage : CellarMap.Closest(you, me, who, State.IsLeverPulled);
        // Now and then again, for whoever was pushed aside.
        if (goal == led && sinceLed < 3f) return;
        (led, sinceLed) = (goal, 0f);
        Stage.Partner.Errand = goal >= 0 && CellarMap.Find(me, goal, who, State.IsLeverPulled, way) ? way : null;
    }

    static bool IsClear(Vector3 from, Vector3 to) => !Physics.Linecast(from + Vector3.up * 0.7f, to + Vector3.up * 0.7f, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController;

    void Work(CellarErrand errand, Player body, int who)
    {
        working = 0f;
        if (errand == CellarErrand.Tongs) StartCoroutine(TakeTongs(body, who));
        else if (errand == CellarErrand.Lever) Rules.Use(CellarUse.Lever, who);
        else if (errand == CellarErrand.Lamp && State.LampBy != who) Rules.Use(CellarUse.Lamp, who);
    }

    IEnumerator TakeTongs(Player body, int who)
    {
        yield return Climb(body, Top);
        climbing = body;
        yield return new WaitForSeconds(0.7f);
        if (IsAlone) Rules.Use(CellarUse.Tongs, who);
        yield return Climb(body, CellarMap.Places[CellarMap.CrateFront]);
    }

    static Vector3 Top => new Vector3(CellarMap.CrateTo + 0.12f, CellarMap.CrateHigh + 0.02f, CellarMap.CrateZ);

    // Too high to step on, so with a hand on it.
    IEnumerator Climb(Player body, Vector3 to)
    {
        climbing = body;
        Vector3 from = body.transform.position;
        bool isUp = to.y > from.y;
        for (float t = 0f; t < 1f;)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / ClimbSeconds);
            // First up and then over, or the other way round.
            float early = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.5f)), late = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.5f - 0.5f));
            Vector3 place = Vector3.Lerp(from, to, isUp ? late : early);
            place.y = Mathf.Lerp(from.y, to.y, isUp ? early : late);
            body.Place(place, body.transform.eulerAngles.y, body.State.Up);
            yield return null;
        }
        Mixer.Here.Step(to, 0.7f);
        climbing = null;
    }

    // Where you walked, to put somebody behind you who got lost.
    void Remember(Vector3 place)
    {
        float moved = crumbs.Count == 0 ? float.PositiveInfinity : Vector3.Distance(crumbs[crumbs.Count - 1], place);
        if (moved < Crumb) return;
        if (moved > Jump) crumbs.Clear();
        if (crumbs.Count == Crumbs) crumbs.RemoveAt(0);
        crumbs.Add(place);
    }

    void Fetch(Player body)
    {
        Transform eye = Stage.Me.Eye;
        if (Sight.Sees(eye, body.transform.position)) return;
        for (int i = crumbs.Count - 1; i >= 0; i--)
        {
            if (Vector3.Distance(crumbs[i], Stage.Me.transform.position) < 2.5f || Sight.Sees(eye, crumbs[i])) continue;
            body.Place(crumbs[i], Stage.Me.transform.eulerAngles.y, 0f);
            lost = 0f;
            return;
        }
    }
}
