using System;
using UnityEngine;

[Serializable]
public class SpiritState : HeldState
{
    // Where the glass is on the board, and how often it went over the edge.
    public Vector2 Glass;
    public int Falls;
}

// The witch room, together: both have a hand on the glass and push it to the letter that glows, and something pushes along. Alone that is the partner. When the word is there the glass goes on by itself.
[DefaultExecutionOrder(27)]
public class SpiritBoard : HeldChore<SpiritState>
{
    // Half of the board, from its middle.
    public const float HalfWide = 0.43f, HalfHigh = 0.24f;
    static readonly string[] Words = { "COLD", "GONE", "DUST", "LAMB", "HUNG" };
    const string Answer = "BEHIND";
    // Metres for one degree of the mouse when he pushes alone, and how much of that is left with two.
    const float PerDegree = 0.006f, Shared = 0.6f;
    // What the ghost does: it wanders, and alone it also helps.
    const float Wanders = 0.03f, Helps = 0.035f;
    const float Finds = 0.032f, StaysFor = 0.35f, FallHeard = 14f, AnswersFrom = 1f, AnswerEvery = 0.75f, LetterSize = 0.0056f;

    // On the board: x to the right of whoever reads, y away from him, and z down.
    public Transform Page, Glass, Glow;
    public Transform[] StandAt;
    public MeshFilter Letters;

    Vector2 pushed, shown;
    float stays, sinceDone = 100f, moves;
    int letters = -1, falls = -1, answered;

    protected override int Handles => 2;
    protected override Vector3 Stand(int handle) => InRoom(StandAt[handle]);

    void Awake()
    {
        var ink = new Ink(1313);
        for (int i = 0; i < 26; i++)
        {
            string letter = ((char)('A' + i)).ToString();
            ink.Write(Pen.Host, letter, LetterAt(letter[0]) + new Vector2(-Ink.Wide(letter) / 2f, Ink.TallMiddle) * LetterSize, LetterSize, 1f);
        }
        Letters.sharedMesh = ink.ToMesh(null);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Destroy(Letters.sharedMesh);
    }

    // Two rows that hang like a smile the wrong way round.
    public static Vector2 LetterAt(char letter)
    {
        int i = letter - 'A', from = i % 13 - 6;
        return new Vector2(from * 0.06f, (i < 13 ? 0.13f : 0f) - 0.0018f * from * from);
    }

    string Word => Words[Dice().Next(Words.Length)];
    int Found => Mathf.RoundToInt(State.Much * Words[0].Length);
    // For a trial.
    public Vector2 Goal => LetterAt(Word[Mathf.Min(Found, Words[0].Length - 1)]);
    bool IsOff => Mathf.Abs(State.Glass.x) > HalfWide || Mathf.Abs(State.Glass.y) > HalfHigh;

    // ---- Where it is decided

    protected override void Begin(float much) { }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.What != HeldWish.Move || ask.Which is < 0 or > 1 || State.Hold[ask.Which] != body) return;
        State.Glass += ask.By * (Chores.Now.NeedsTwo(Chore.Task) ? Shared : 1f);
    }

    protected override void Go(float delta)
    {
        if (State.Hold[0] < 0 && State.Hold[1] < 0)
        {
            stays = 0f;
            return;
        }
        Vector2 way = Goal - State.Glass;
        float t = Time.time * 0.6f;
        State.Glass += new Vector2(Mathf.PerlinNoise(t, 3.3f) - 0.5f, Mathf.PerlinNoise(7.7f, t) - 0.5f) * (2f * Wanders * delta);
        if (!Chores.Now.NeedsTwo(Chore.Task)) State.Glass += Vector2.ClampMagnitude(way, Helps * delta);
        Changed();
        if (IsOff)
        {
            State.Glass = Vector2.zero;
            State.Falls++;
            Blunder(Stand(0), FallHeard);
        }
        stays = way.magnitude < Finds ? stays + delta : 0f;
        if (stays < StaysFor) return;
        stays = 0f;
        State.Much = (Found + 1f) / Words[0].Length;
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle) => !IsOpen || !MayGrab(handle) ? "" : Mine == handle ? "Push the glass to the letter that glows" : "Put your hand on the glass";
    public override HandMove MoveOf(int handle) => Mine == handle ? HandMove.Round : HandMove.Hold;

    protected override void Grabbed(int handle) => pushed = Vector2.zero;

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        pushed += Hands() * PerDegree;
        Lead(StandAt[Mine].position, Page.position, delta);
        if (pushed == Vector2.zero || !MayTell()) return;
        Push(Mine, pushed);
        pushed = Vector2.zero;
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        BendOver(Page.position, 0.36f, 0.62f, delta);
        sinceDone += delta;
        Hear();
        Vector2 goal = IsDone ? Spells() : State.Glass, before = shown;
        shown = Vector2.Lerp(shown, goal, 1f - Mathf.Exp(-(IsDone ? 6f : 12f) * delta));
        moves = Mathf.Lerp(moves, (shown - before).magnitude / Mathf.Max(delta, 0.001f), 1f - Mathf.Exp(-8f * delta));
        if (State.IsOn && moves > 0.02f && IsHeard) Mixer.Here.Keep("Glass slides", Glass, Mathf.Clamp01(moves * 2f) * 0.7f, 0.85f + 0.4f * Mathf.Clamp01(moves));
        Glass.SetPositionAndRotation(Page.TransformPoint(shown), Page.parent.rotation);
        bool isAnswering = IsDone && sinceDone > AnswersFrom && answered < Answer.Length;
        Set(Glow, IsOpen || isAnswering);
        Vector2 glows = isAnswering ? LetterAt(Answer[answered]) : Goal;
        Glow.position = Page.TransformPoint(new Vector3(glows.x, glows.y, -0.0006f));
        Glow.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.time * 4f));
        if (!IsOpen && !isAnswering) return;
        Light.Show(isAnswering ? 0.8f : 0.55f, new Color(0.72f, 0.95f, 0.88f));
        for (int i = 0; i < 2; i++)
            if (IsOpen && IsHeld(i)) ChoreHands.Now.Put(Mine == i ? Me : Holder(i), 1, Glass, new Vector3(i == 0 ? 0.025f : -0.025f, 0.09f, 0.03f), ChoreHands.Flat(1, Vector3.back, Vector3.down), false);
    }

    void Hear()
    {
        int found = State.IsOn ? Found : 0;
        if (letters >= 0 && found > letters) Sound("Glass stops", Glass.position, 0.9f, 0.9f + 0.06f * found);
        letters = Counted(found);
        if (falls >= 0 && State.Falls > falls) Sound("Glass falls over", Glass.position, 1f);
        falls = Counted(State.Falls);
    }

    // Letter after letter, and nobody touches it.
    Vector2 Spells()
    {
        int now = Mathf.Clamp(Mathf.FloorToInt((sinceDone - AnswersFrom) / AnswerEvery), 0, Answer.Length);
        if (now > answered)
        {
            answered = now;
            Sound("Glass stops", Glass.position, 0.9f, 0.8f);
            if (House.Now.Here == Chore.Room) Tell(Answer.Substring(0, now), now == Answer.Length ? 2.5f : 1.2f);
            if (now == Answer.Length)
            {
                Transform eye = Crew.Now.View.transform;
                Sound("Whisper beside", eye.position - eye.forward * 0.7f, 1f);
            }
        }
        return sinceDone < AnswersFrom ? State.Glass : LetterAt(Answer[Mathf.Min(now, Answer.Length - 1)]);
    }

    protected override void Finished() => (sinceDone, answered) = (0f, 0);
}
