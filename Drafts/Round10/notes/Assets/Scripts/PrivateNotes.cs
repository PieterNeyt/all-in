using System;
using System.Collections;
using UnityEngine;

// The only thing to ask: my friend may read it.
[Serializable]
public struct NoteAsk
{
    public bool IsShown;
}

// The host gives both a paper at the same moment, and each thinks to be the only one. Hold the key and the friend reads it too. At the table he lets
// something slip, and at the very end both see everything. Outlives the scenes, from the chain to the end of the dinner.
// The computer that decides sends each paper only to the computer it is for (NoteState.For).
public class PrivateNotes : Post<NoteState, NoteAsk>
{
    // Not made yet: a paper that is pushed into a hand.
    const string PaperSound = "Rug lifted", KeptKey = "Papers", IntoKey = "Papers into ";
    const float Reads = 10f, ReadsFriend = 8f, ReadsAnswer = 3.5f, Held = 0.45f, SpeaksAfter = 1.5f;

    static readonly string[] Thanks = { "Thank you. I saw it.", "How kind. Do not tell the other one.", "Perfect. I have written it down.", "You are my favourite. I say that to everybody. Not today." };
    static readonly string[] Pities = { "A pity. I had already told the others.", "You forgot. It is all right. I did not.", "Never mind. I will ask somebody behind you.", "The last guest did not want to either." };

    public static PrivateNotes Now { get; private set; }
    // The key of the note went down and up again. The plan of the castle opens on it as well.
    public static bool IsTapped { get; private set; }

    // Another night, or another part of it: what is kept counts, and not what is still here.
    static bool isStrange = true;

    NetStage stage;
    Moving castle;
    DinnerTable table;
    Stage words;
    bool isNight;
    // My body, also when there is no scene.
    int me;

    // Only where it is decided.
    NoteRules rules;
    NoteWatch watch;
    NoteMate mate;
    float speaksIn = -1f;

    NoteSheet sheet;
    bool isOpen, isPressed;
    float left, pressedFor;
    // What was shown on this computer, and of which body.
    int seenBody = -1, seenCount, seenShown;
    NoteEnd seenEnd;

    protected override string Line => "notes";
    protected override NoteState ForGuest => State.For(1 - me);

    NotePile Mine => State.Piles[me];
    public bool CanShow => isNight && Mine.Open != null;

    // In the castle the paper lies on the plan, instead of the letter that everybody has read.
    public static string OnPlan => Now.CanShow && Now.Mine.Open.Of.Place == NotePlace.Castle
        ? $"Only for you.\n\n{Now.Mine.Open.Note.Words}\n\nYou can show this to your friend: hold {Keys.Cap(Do.Note)}.\n\nI would not.\n\nYour host" : GuideRules.Letter;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        (IsTapped, isStrange) = (false, true);
        Now = new GameObject("Private notes").AddComponent<PrivateNotes>();
        DontDestroyOnLoad(Now.gameObject);
    }

    // ---- What is kept, see Chapters

    public static string Kept
    {
        get => PlayerPrefs.GetString(KeptKey, "");
        set => PlayerPrefs.SetString(KeptKey, value);
    }

    // A part begins: from here it can be played again.
    public static void Remember(string scene) => PlayerPrefs.SetString(IntoKey + scene, Kept);

    // This part was chosen in the menu.
    public static void GoBack(string scene) => (Kept, isStrange) = (PlayerPrefs.GetString(IntoKey + scene, ""), true);

    void Awake() => sheet = new NoteSheet(transform);

    void Start()
    {
        Tune.Slider("Notes/First pair at (h)", () => NoteTimes.First - 12f, v => NoteTimes.First = v + 12f, 6f, 11f, this);
        Tune.Slider("Notes/Second pair at (h)", () => NoteTimes.Second - 12f, v => NoteTimes.Second = v + 12f, 6f, 11f, this);
        Tune.Button("Notes/A pair now", () => Bring(table != null ? NotePlace.Table : castle != null ? NotePlace.Castle : NotePlace.Chained), this);
        Tune.Button("Notes/The last page", () => { State.IsTold = true; StartCoroutine(TellAll()); }, this);
        Tune.Text("Notes/Now", () => !isNight || Mine.Last == null ? "" : $"{Mine.Last.Of.Name} {Mine.Last.Side}, {Mine.Last.End}, {Mine.Last.Age:0} s, {Mine.Last.Far:0.0}", this);
    }

    protected override void Update()
    {
        IsTapped = false;
        if (stage != NetStage.Now) Enter();
        base.Update();
        if (!isNight) return;
        me = Me;
        Press();
        if (Decides && Time.deltaTime > 0f && !Passage.IsShut) Decide(Time.deltaTime);
    }

    void Enter()
    {
        stage = NetStage.Now;
        string scene = stage == null ? "" : stage.gameObject.scene.name;
        isNight = scene == "Hall" || scene == "Castle" || scene == "Dinner";
        if (!isNight) return;
        (castle, table, words) = (FindAnyObjectByType<Moving>(), FindAnyObjectByType<DinnerTable>(), FindAnyObjectByType<Stage>());
        me = Me;
        if (!Decides) return;
        if (scene == "Hall" || isStrange) Load(scene == "Hall");
        (isStrange, speaksIn) = (false, -1f);
        (rules, watch, mate) = (new NoteRules(State, Environment.TickCount), new NoteWatch(stage, castle, table, FindAnyObjectByType<SmallRooms>()), new NoteMate(stage, table));
    }

    void Load(bool isNew)
    {
        NoteState kept = Kept == "" ? new NoteState() : JsonUtility.FromJson<NoteState>(Kept);
        // Only which pairs were used outlives a night.
        State = isNew ? new NoteState { Met = kept.Met } : kept;
        State.IsTold = false;
        seenBody = -1;
        Mark();
    }

    void Mark()
    {
        Kept = JsonUtility.ToJson(State);
        Changed();
    }

    // ---- Where it is decided

    // Also called by the story: when the chain is on, and when both sit at the table.
    public void Bring(NotePlace place)
    {
        // A part that is played again brings no second one to the table: the last page has room for five.
        if (Decides && isNight && State.Count(place) < (place == NotePlace.Castle ? 2 : 1) && rules.Give(place, watch.Of(0), watch.Of(1), IsAlone ? 1 - me : -1)) Mark();
    }

    // What he lets slip at the table, the first or the second time: a group of lines, or "".
    public string Slip(int which) => rules.Slip(which);

    protected override void Judge(NoteAsk ask, int body)
    {
        if (rules == null || !rules.Show(body)) return;
        speaksIn = SpeaksAfter;
        Mark();
    }

    void Decide(float delta)
    {
        watch.Look(delta);
        if (rules.Step(watch.Of(0), watch.Of(1), delta)) Mark();
        if (mate.Step(State, delta)) Judge(new NoteAsk(), 1 - me);
        if (castle != null) InCastle();
        if (table != null) AtTable();
        if (speaksIn >= 0f) Speak(delta);
    }

    void InCastle()
    {
        CastleState now = castle.State;
        if ((now.IsOver || now.Struck >= Ring.Midnight) && rules.CloseAll()) Mark();
        // Not while he stands somewhere, and not in the middle of a door.
        if (now.IsBegun && !rules.IsAnyOpen && NoteTimes.IsTime(now.Clock, State.Count(NotePlace.Castle)) && IsCalm && !stage.Story.State.IsHostHere && now.Port < 0) Bring(NotePlace.Castle);
    }

    void AtTable()
    {
        // Whatever comes next needs their hands, and nobody may think that a paper is a part of it.
        if (table.State.Step > DinnerStep.Toast && rules.CloseAll()) Mark();
        if (!table.State.IsContinued || State.IsTold) return;
        State.IsTold = true;
        Mark();
    }

    bool IsCalm => stage.Story.IsQuiet && !stage.Story.State.IsHushed && !stage.Story.State.IsHeld;

    // He noticed. In the hall he is gone already, and once the table has to be set there is enough to listen to.
    void Speak(float delta)
    {
        speaksIn = Mathf.Max(0f, speaksIn - delta);
        bool isHere = castle != null && castle.State.IsBegun && castle.State.Struck < Ring.Midnight || table != null && table.State.Step == DinnerStep.Table;
        if (speaksIn > 0f || !isHere || !IsCalm) return;
        speaksIn = -1f;
        stage.Story.Remark("notes.private");
    }

    // ---- What whoever plays here sees

    void Press()
    {
        if (!stage.Me.HasControl)
        {
            isPressed = false;
            return;
        }
        if (Keys.Down(Do.Note)) (isPressed, pressedFor, IsTapped) = (CanShow, 0f, !CanShow);
        if (isPressed)
        {
            pressedFor += Time.deltaTime;
            IsTapped = Keys.Up(Do.Note);
            isPressed = !IsTapped && pressedFor < Held;
            if (!IsTapped && !isPressed) Ask(new NoteAsk { IsShown = true });
        }
        // In the castle the key is for the plan, and the paper lies on that.
        if (!IsTapped || castle != null || Mine.Last == null) return;
        if (isOpen) isOpen = false;
        else Open(Mine.Last, float.PositiveInfinity);
    }

    // At midnight and once he has left the table, nobody looks at a paper any more.
    bool IsTooLate => castle != null && castle.State.Struck >= Ring.Midnight || table != null && table.State.Step > DinnerStep.Toast;

    void LateUpdate()
    {
        if (isNight) Notice();
        // One text at a time.
        bool may = isNight && !IsTooLate && stage.Me.HasControl && !words.IsSaying && !Guide.IsReading;
        if (may) left -= Time.deltaTime;
        if (left <= 0f) isOpen = false;
        sheet.Go(isOpen && may, Time.deltaTime);
    }

    void Notice()
    {
        int count = Mine.Slips.Count, shown = 0;
        foreach (NoteSlip slip in State.Piles[1 - me].Slips) if (slip.End == NoteEnd.Shown) shown++;
        NoteEnd end = Mine.Last == null ? NoteEnd.Open : Mine.Last.End;
        bool isSame = seenBody == me;
        // Somebody who was just taken over has read its paper already. At the end there is a page for all of them.
        if ((isSame || seenBody < 0) && !State.IsTold)
        {
            if (end == NoteEnd.Open && count > 0 && (!isSame || count != seenCount)) Get(Mine.Last);
            else if (isSame && end != seenEnd && end != NoteEnd.Open) Answer(Mine.Last);
            if (isSame && shown > seenShown) GetFriends();
        }
        else if (!isSame) isOpen = false;
        (seenBody, seenCount, seenEnd, seenShown) = (me, count, end, shown);
    }

    void Get(NoteSlip slip)
    {
        Open(slip, Reads);
        Rustle();
    }

    void Open(NoteSlip slip, float seconds)
    {
        (isOpen, left) = (true, seconds);
        bool isYours = slip.End == NoteEnd.Open;
        sheet.Write(slip.Of.Place == NotePlace.Table ? "UNDER YOUR PLATE, ONLY FOR YOU" : "ONLY FOR YOU",
            slip.Of.Place == NotePlace.Chained ? "Your friend did not get one.\n" + slip.Note.Words : slip.Note.Words, slip.End, isYours, isYours && castle == null);
    }

    void Answer(NoteSlip slip)
    {
        (isOpen, left) = (true, ReadsAnswer);
        string[] says = slip.End == NoteEnd.Done ? Thanks : Pities;
        sheet.Write("ONLY FOR YOU", slip.End == NoteEnd.Shown ? "Not any more. Your friend reads it now." : says[slip.Pair % says.Length], slip.End, false, false);
    }

    void GetFriends()
    {
        NoteSlip slip = State.Piles[1 - me].Slips.FindLast(s => s.End == NoteEnd.Shown);
        (isOpen, left) = (true, ReadsFriend);
        sheet.Write("YOUR FRIEND SHOWS YOU THIS", slip.Note.Words, NoteEnd.Open, false, false);
        Rustle();
    }

    void Rustle()
    {
        Transform eye = stage.Me.Eye;
        Mixer.Here.Play(PaperSound, eye.position - eye.forward * 0.4f, 0.45f).pitch = 1.9f;
    }

    // The last page, on both computers. A guest waits a moment for the papers of the other one.
    public IEnumerator TellAll()
    {
        for (float t = 0f; t < 3f && !State.IsTold; t += Time.deltaTime) yield return null;
        if (!State.IsTold || Mine.Slips.Count == 0) yield break;
        string nameOf(int body) => Plan.Names[(int)stage.Bodies[body].Who] + (body == me ? ", YOU" : "");
        yield return NotePage.Show(State, nameOf(0), nameOf(1));
    }
}
