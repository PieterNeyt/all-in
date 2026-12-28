using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class SeasonState : HeldState
{
    // Which jar every round wants.
    public int[] Wants = new int[0];
    // How far the spoon is on its way to the mouth, and whether this round has been tasted.
    public float Up;
    public bool IsTasted;
    // The last jar that went in, how many did, and how many of those the soup spat out again.
    public int Thrown, Throws, Spits;
}

// The kitchen, alone: taste the soup, see in the shine of the spoon by your own face what it lacks, and throw that in. The wrong thing it only spits out.
[DefaultExecutionOrder(27)]
public class SeasonSoup : HeldChore<SeasonState>
{
    public const int Spoon = 0, Kinds = 4;
    const int Rounds = 3;
    const float ToMouth = 40f, SpitHeard = 14f, Flies = 0.55f, Shines = 0.35f, SipsUntil = 0.8f;
    // Salt, pepper, lemon and honey: what it tastes like without, and what the hand does.
    static readonly string[] Lacks = { "It tastes of nothing at all.", "It is cold as a grave.", "It is sickly sweet.", "It is so sour." }, Throw = { "Throw in salt", "Throw in a red pepper", "Throw in half a lemon", "Throw in honey" };

    public Transform Ladle, LadleRest, StandAt, Soup;
    public Transform[] Jars, Bits;
    // By body, and of each what it looks like when something lacks.
    public Transform[] Faces, Looks;
    public Material Mist;

    ChoreMist mist;
    float up, shownUp, shine, sinceThrow = 100f, sinceSpit = 100f, sinceDone = 100f;
    int throws = -1, spits = -1;
    bool wasTasted;

    protected override int Handles => 1;
    protected override Vector3 Stand(int handle) => InRoom(StandAt);

    void Awake() => mist = new ChoreMist(Mist, 10);

    protected override void OnDestroy()
    {
        base.OnDestroy();
        mist?.Gone();
    }

    int Round => Mathf.Min(Rounds - 1, Mathf.FloorToInt(State.Much * Rounds + 0.01f));
    int Want => State.Wants[Round];

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        System.Random dice = Dice();
        State.Wants = Enumerable.Range(0, Kinds).OrderBy(_ => dice.Next()).Take(Rounds).ToArray();
        State.IsTasted = false;
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.What == HeldWish.Move)
        {
            if (State.Hold[Spoon] == body) State.Up = Mathf.Clamp01(ask.To);
            return;
        }
        if (ask.Which == Spoon)
        {
            if (State.Hold[Spoon] == body) State.IsTasted = true;
            return;
        }
        int jar = ask.Which - 1;
        if (jar < 0 || jar >= Kinds || !State.IsTasted || !CanWork(body, InRoom(Jars[jar]), Reach)) return;
        (State.Thrown, State.Throws) = (jar, State.Throws + 1);
        if (jar != Want)
        {
            State.Spits++;
            Blunder(Stand(Spoon), SpitHeard);
            return;
        }
        State.IsTasted = false;
        State.Much = (Round + 1f) / Rounds;
    }

    protected override void Dropped(int handle) => State.Up = 0f;

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        if (handle != Spoon) return !State.IsTasted ? Prompts.No("Taste the soup first") : sinceThrow < Flies ? "" : Throw[handle - 1];
        return !MayGrab(Spoon) ? "" : Mine != Spoon ? "Taste the soup" : State.IsTasted ? "Look at your face in the spoon" : "Bring the spoon to your mouth";
    }

    public override HandMove MoveOf(int handle) => handle != Spoon ? HandMove.None : Mine != Spoon ? HandMove.Hold : State.IsTasted ? HandMove.Watch : HandMove.Up;

    public override bool IsHeldAt(int handle) => handle == Spoon;

    public override void Use(int handle)
    {
        if (handle == Spoon) base.Use(handle);
        else if (PromptOf(handle) is string prompt && prompt != "" && !Prompts.IsRefusal(prompt)) Say(HeldWish.Step, handle);
    }

    protected override void Grabbed(int handle) => up = State.IsTasted ? 1f : 0f;

    protected override void Handle(float delta)
    {
        if (Mine != Spoon) return;
        Lead(StandAt.position, State.IsTasted ? Ladle.position : Soup.position + Vector3.up * 0.25f, delta);
        up = Mathf.Clamp01(up + Hands().y / ToMouth);
        if (State.IsTasted) up = 1f;
        if (!MayTell()) return;
        Say(HeldWish.Move, Spoon, up);
        if (up >= 1f && !State.IsTasted) Say(HeldWish.Step, Spoon);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        bool isOn = State.IsOn, isAt = IsOpen && IsHeld(Spoon);
        shownUp = Mathf.Lerp(shownUp, !isAt ? 0f : Mine == Spoon ? up : State.Up, ChoreKit.Near(14f, delta));
        shine = Mathf.MoveTowards(shine, isAt && State.IsTasted ? 1f : 0f, delta / Shines);
        Pose(isAt);
        Hear();
        Fly(delta);
        sinceSpit += delta;
        sinceDone += delta;
        // It goes round, jumps when it spits, and swells before it belches.
        float jump = sinceSpit < 0.5f ? Mathf.Sin(sinceSpit * 2f * Mathf.PI) * 0.09f : 0f, swells = sinceDone < 1f ? 0.07f * Mathf.Sin(sinceDone * Mathf.PI) : 0f;
        Soup.localScale = new Vector3(1f, 1f + 9f * (Mathf.Max(0f, jump) + swells), 1f);
        Soup.localRotation = Quaternion.Euler(0f, Time.time * 7f, 0f);
        if (IsOpen && isAt) Light.Show(0.4f, new Color(1f, 0.78f, 0.6f));
        if (!IsHeard) return;
        mist.Show(Chore.Room, Soup.position, Vector3.up * (sinceDone < 2f ? 1.1f : 0.6f), 0.5f, sinceDone < 2f ? 1f - sinceDone / 2f : sinceSpit < 0.6f ? 0.8f : isOn && !IsDone ? 0.18f : 0f, new Color(0.75f, 0.68f, 0.55f));
    }

    // Out of the soup to his mouth, and then before his eyes with its bowl towards him.
    void Pose(bool isAt)
    {
        Set(Ladle, State.IsOn);
        int body = Mine == Spoon ? Me : Holder(Spoon);
        for (int i = 0; i < Faces.Length; i++) Set(Faces[i], isAt && i == body && shine > 0.5f);
        if (!isAt)
        {
            Ladle.SetPositionAndRotation(LadleRest.position, LadleRest.rotation);
            return;
        }
        Transform eye = Crew.Now.Bodies[body].Eye;
        Vector3 ahead = eye.forward, away = new Vector3(ahead.x, 0f, ahead.z).normalized;
        Vector3 mouth = eye.position + away * 0.16f + Vector3.down * 0.13f, before = eye.position + ahead * 0.34f + eye.up * -0.02f;
        float t = Mathf.SmoothStep(0f, 1f, shownUp), s = Mathf.SmoothStep(0f, 1f, shine);
        Vector3 at = Vector3.Lerp(Vector3.Lerp(LadleRest.position, mouth, t) + Vector3.up * (0.15f * Mathf.Sin(t * Mathf.PI)), before, s);
        Quaternion turn = Quaternion.Slerp(Quaternion.Slerp(LadleRest.rotation, Quaternion.LookRotation(-away, Vector3.up), Mathf.Clamp01(t * 2f)), Quaternion.LookRotation(eye.up, -ahead), s);
        Ladle.SetPositionAndRotation(at, turn);
        ChoreHands.Now.Put(body, 1, Ladle, new Vector3(0f, 0.035f, -0.24f), Around(Vector3.forward, Vector3.down), true);
        if (shine <= 0.5f || State.Wants.Length == 0) return;
        for (int i = 0; i < Kinds; i++) Set(Looks[body * Kinds + i], i == Want);
        // Nobody keeps such a face still.
        Faces[body].localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward) * Quaternion.Euler(0f, 0f, (Want == 1 ? 2.5f * Mathf.Sin(Time.time * 47f) : 4f * Mathf.Sin(Time.time * 2.3f)));
    }

    void Hear()
    {
        if (throws >= 0 && State.Throws > throws) sinceThrow = 0f;
        throws = Counted(State.Throws);
        if (State.IsTasted && !wasTasted && spits >= 0)
        {
            Sound("Chore slurp", Ladle.position, 0.9f);
            if (Holder(Spoon) == Me) Tell(Lacks[Want], 3f);
        }
        wasTasted = State.IsTasted;
        // It lands first.
        if (sinceThrow < Flies) return;
        if (spits >= 0 && State.Spits > spits)
        {
            sinceSpit = 0f;
            Sound("Chore soup spits", Soup.position, 1f);
            if (House.Now.Here == Chore.Room && State.IsTasted) Tell("It spits that out again", 2f);
        }
        spits = Counted(State.Spits);
    }

    void Fly(float delta)
    {
        float before = sinceThrow;
        sinceThrow += delta;
        float t = Mathf.Clamp01(sinceThrow / Flies);
        for (int i = 0; i < Kinds; i++)
        {
            Set(Bits[i], t < 1f && i == State.Thrown);
            if (t >= 1f || i != State.Thrown) continue;
            Bits[i].SetPositionAndRotation(Vector3.Lerp(Jars[i].position + Vector3.up * 0.12f, Soup.position, t) + Vector3.up * (0.4f * Mathf.Sin(t * Mathf.PI)), Quaternion.Euler(t * 400f, t * 260f, 0f));
        }
        if (before < Flies && sinceThrow >= Flies) Sound("Chore soup slops", Soup.position, 0.9f);
    }

    protected override void Finished()
    {
        sinceDone = 0f;
        Sound("Chore cauldron belches", Soup.position, 1f);
    }
}
