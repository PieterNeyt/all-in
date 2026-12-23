import {edit} from './e.mjs';
edit('Assets/Scripts/ClockGame.cs',[
[`public enum ClockWish : byte { Grab, Leave, Hit }`,`public enum ClockWish : byte { Grab, Leave, Hit, Stop }`],
[`    public ClockWish What;
}

// The clock room, a game of timing: the thin`,`    public ClockWish What;
    public int Which;
}

// The clock room, a game of timing: first the small clocks that run for both, "Does this one go for you?" Then the thin`],
[`    const float Angle = 22f,`,`    public const int Lift = 0, Ear = 1, ClockFrom = 10;
    const float RunsAt = 200f, UnwindTime = 2.5f, LooksFrom = 3.4f, LooksAt = 0.35f;
    const float Angle = 22f,`],
[`    public Transform[] Wheels;`,`    // The minute hands of the small clocks within reach.
    public Transform[] Small;
    // Somebody who stands behind the glass of the dial.
    public Transform Shadow;
    public Transform[] Wheels;`],
[`    Quaternion leverUp;`,`    Quaternion leverUp;
    Quaternion[] smallRests;
    float[] smallTurns;
    float unwinds, earFor;
    int stopped, wrong;`],
[`    protected override int Progress => State.Hour + (State.Left > 0f ? 1 : 0);
    protected override int Fails => State.Late;

    void Awake() => leverUp = Lever.localRotation;
`,`    protected override int Progress => State.Stopped.Count + State.Hour + (State.Left > 0f ? 1 : 0);
    protected override int Fails => State.Late + State.Wrong;
    bool IsLoose => State.Stopped.Count >= ClockRules.Clocks;

    void Awake()
    {
        leverUp = Lever.localRotation;
        smallRests = Array.ConvertAll(Small, s => s.localRotation);
        smallTurns = new float[Small.Length];
        Shadow.gameObject.SetActive(false);
    }
`],
[`new ClockRules(State);`,`new ClockRules(State, Environment.TickCount, Small.Length);`],
[`        if (IsDone || State.Left > 0f) return "";
        return State`,`        if (handle == Ear) return earFor > 0f ? "" : "Listen at the wall";
        if (handle >= ClockFrom) return IsLoose || IsDone || State.Stopped.Contains(handle - ClockFrom) ? "" : "Stop this clock";
        if (IsDone || State.Left > 0f) return "";
        if (!IsLoose) return "Stuck. A small clock still runs";
        return State`],
[`        if (!IsDone) Ask(new ClockAsk { What = State`,`        if (handle == Ear) Listen();
        else if (handle >= ClockFrom) Ask(new ClockAsk { What = ClockWish.Stop, Which = handle - ClockFrom });
        else if (!IsDone) Ask(new ClockAsk { What = State`],
[`    protected override void Judge(ClockAsk ask, int body)
    {
        if (rules == null) return;
        if (ask`,`    // Something behind the wall keeps the time as well.
    void Listen()
    {
        earFor = 4f;
        for (int i = 0; i < 3; i++) Sound("Heartbeat", Stage.Me.Eye.position + Stage.Me.Eye.forward * 0.6f, 0.9f, 0.8f).PlayDelayed(i * 1.1f);
    }

    protected override void Judge(ClockAsk ask, int body)
    {
        if (rules == null) return;
        if (ask.What == ClockWish.Stop)
        {
            if (rules.Stop(ask.Which)) Changed();
            return;
        }
        if (ask`],
[`    protected override string Hint(Player me)
    {`,`    protected override string Hint(Player me)
    {
        if (!IsLoose) return IsAlone ? "The lever is stuck. A small clock on the wall still runs. Stop it." : "Some small clocks run. Your friend sees others. Stop the one that runs for you both.";`],
[`        Pull(delta);
        Strike(delta);`,`        Run(delta);
        Pull(delta);
        Strike(delta);
        Appear(delta);
        earFor -= delta;`],
[`    // The host breathes in, and`,`    // Every computer shows the clocks of whoever plays there. The last one that stops lets all of them unwind.
    void Run(float delta)
    {
        if (State.Stopped.Count > stopped)
        {
            Vector3 at = Small[State.Stopped[State.Stopped.Count - 1]].position;
            Sound("Door lock", at, 1f, 1.2f);
            if (IsLoose)
            {
                unwinds = UnwindTime;
                Sound("Clock gears", at, 0.8f);
                Sound("Door bangs", Lever.position, 1f, 0.8f);
                if (!IsCatchingUp) Tell("Something came loose, up the stairs.", 6f);
            }
        }
        if (State.Wrong > wrong) Sound("Clock laugh", Small[State.Touched].position, 0.7f, 1.4f);
        (stopped, wrong) = (State.Stopped.Count, State.Wrong);
        unwinds -= delta;
        for (int i = 0; i < Small.Length; i++)
        {
            float speed = unwinds > 0f ? -1400f : !IsLoose && !IsDone && State.Runs(i, Me) && (!IsAlone || i == State.Right) ? RunsAt : 0f;
            if (speed == 0f) continue;
            smallTurns[i] = Mathf.Repeat(smallTurns[i] + speed * delta, 360f);
            Small[i].localRotation = smallRests[i] * Quaternion.Euler(0f, 0f, -smallTurns[i]);
        }
    }

    // While he holds his breath he bends to the glass to see who is there.
    void Appear(float delta)
    {
        bool isThere = breath > 0f;
        if (Shadow.gameObject.activeSelf != isThere) Shadow.gameObject.SetActive(isThere);
        if (!isThere) return;
        float gone = ClockRules.BreathTime - breath, t = Mathf.SmoothStep(0f, 1f, gone / 1.6f) * Mathf.SmoothStep(0f, 1f, breath / 1.1f);
        Vector3 at = Shadow.localPosition;
        Shadow.localPosition = new Vector3(Mathf.Lerp(LooksFrom, LooksAt, t), at.y, at.z);
    }

    // The host breathes in, and`],
[`        if (State.Left <= 0f) State.Left`,`        if (!IsLoose) rules.Stop(State.Right);
        else if (State.Left <= 0f) State.Left`],
]);
edit('Assets/Scripts/LiftRug.cs',[[`    public string Prompt => isUp`,`    public bool IsUp => isUp;
    public string Prompt => isUp`]]);
