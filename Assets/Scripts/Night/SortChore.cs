using System;
using System.Linq;
using System.Text;
using UnityEngine;

[Serializable]
public class SortState : ChoreState
{
    // Of every book: who has his hands on it or -1, whether it is at its hole, and how far it is pushed in, from 0 to 1.
    public int[] By = new int[0];
    public bool[] In = new bool[0];
    public float[] Into = new float[0];
    // Where it lies in the room.
    public Vector3[] At = new Vector3[0];
    public float[] Turn = new float[0];
    public int Burps;
}

public enum SortWish : byte { Take, Put, Push, Leave }

[Serializable]
public struct SortAsk
{
    public SortWish What;
    // Of a book, and for Put of a compartment: they have the same numbers.
    public int Which;
    public float Into;
}

// Library, alone: four books lie about, and the little case wants each with its own colour. A book does not want to go in, and pushes back.
[DefaultExecutionOrder(5)]
public class SortChore : ChoreWork<SortState, SortAsk>
{
    public const int Books = 4;
    const int Shoves = 3;
    // Shove: of the mouse, in degrees. PushesBack: in a second.
    const float Flies = 0.45f, BurpHeard = 8f, Shove = 55f, PushesBack = 0.16f, SticksOut = 0.2f, Stands = 0.75f;

    public Transform[] Covers, Holes, Lies;
    // On the backs, empty in the scene.
    public MeshFilter[] Names;
    public Collider[] Solids;
    public Transform Case;
    public GameObject Candle;
    public Light Lamp;
    public ChoreLight Dim;

    class Flight
    {
        public bool IsIn;
        public int By = -2;
        public Vector3 At, From;
        public Quaternion Turn;
        public float Much = 1f, Into;
    }

    readonly Flight[] flights = new Flight[Books];
    float push;
    int burps, pushes = -1;
    bool isShown, isNamed;

    // What he carries, and what he pushes.
    int HeldBy(int body) => Array.FindIndex(State.By, b => b == body) is int i && i >= 0 && !State.In[i] ? i : -1;
    int PushedBy(int body) => Array.FindIndex(State.By, b => b == body) is int i && i >= 0 && State.In[i] ? i : -1;

    void Awake()
    {
        for (int i = 0; i < Books; i++) flights[i] = new Flight();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        foreach (MeshFilter name in Names) Destroy(name.sharedMesh);
    }

    // ---- Where it is decided

    protected override void Deal(float progress)
    {
        System.Random dice = Dice();
        int[] lies = Enumerable.Range(0, Lies.Length).OrderBy(_ => dice.Next()).Take(Books).ToArray();
        (State.At, State.Turn) = (Array.ConvertAll(lies, l => InRoom(Lies[l])), Array.ConvertAll(lies, l => Lies[l].localEulerAngles.y));
        State.Into = Enumerable.Range(0, Books).Select(i => Mathf.Clamp01(progress * Books - i)).ToArray();
        (State.In, State.By) = (Array.ConvertAll(State.Into, i => i > 0f), Enumerable.Repeat(-1, Books).ToArray());
    }

    protected override void Decide()
    {
        for (int i = 0; i < Books; i++)
        {
            // Who runs off with it has not got it: it lies again where it lay.
            if (State.By[i] < 0 || IsOpen && CanWork(State.By[i], InRoom(Case), State.In[i] ? Reach : float.MaxValue)) continue;
            State.By[i] = -1;
            Changed();
        }
    }

    protected override void Judge(SortAsk ask, int body)
    {
        if (!IsOpen) return;
        int i = ask.Which, held = HeldBy(body);
        bool isFree = Array.IndexOf(State.By, body) < 0;
        if (ask.What == SortWish.Take && isFree && !State.In[i] && State.By[i] < 0 && CanWork(body, State.At[i], Reach)) State.By[i] = body;
        else if (ask.What == SortWish.Put && CanWork(body, InRoom(Case), Reach))
        {
            if (held == i) State.In[i] = true;
            else if (held >= 0)
            {
                State.Burps++;
                Blunder(InRoom(Case), BurpHeard);
            }
            else if (isFree && State.In[i] && State.By[i] < 0 && State.Into[i] < 1f) State.By[i] = body;
        }
        else if (ask.What == SortWish.Push && State.In[i] && State.By[i] == body && ask.Into > State.Into[i])
        {
            Chores.Now.Work(Chore.Task, (ask.Into - State.Into[i]) * Chores.Long / Books);
            State.Into[i] = ask.Into;
            if (ask.Into >= 1f) State.By[i] = -1;
        }
        else if (ask.What == SortWish.Leave && PushedBy(body) >= 0) State.By[PushedBy(body)] = -1;
        else return;
        Changed();
    }

    // ---- Whoever plays here. The books first, then the compartments.

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        int mine = HeldBy(Me), i = handle % Books;
        if (handle < Books) return State.In[i] || State.By[i] >= 0 ? "" : mine < 0 ? "Pick up the book" : Prompts.No("Put away the one you have first");
        if (mine >= 0) return "Put the book in here";
        return !State.In[i] ? Prompts.No("Its book lies about in the room") : State.Into[i] < 1f ? "Push the book in" : "";
    }

    public override HandMove MoveOf(int handle) => IsHeldAt(handle) ? HandMove.Up : HandMove.None;

    public override bool IsHeldAt(int handle) => IsOpen && handle >= Books && (HeldBy(Me) == handle - Books || HeldBy(Me) < 0 && State.In[handle - Books] && State.Into[handle - Books] < 1f);

    public override void Use(int handle)
    {
        if (PushedBy(Me) >= 0) return;
        Ask(new SortAsk { Which = handle % Books, What = handle < Books ? SortWish.Take : SortWish.Put });
    }

    public override void LetGo(int handle) => Ask(new SortAsk { What = SortWish.Leave });

    // As a shove goes on it goes in, and it pushes back as far as the last knock.
    protected override void Handle(float delta)
    {
        int now = PushedBy(Me);
        if (now != pushes && now >= 0) push = State.Into[now];
        pushes = now;
        if (now < 0) return;
        Lead(Case.TransformPoint(new Vector3(Case.InverseTransformPoint(Holes[now].position).x, 0f, Stands)), Holes[now].position + Vector3.up * 0.17f, delta);
        float knock = Mathf.Floor(push * Shoves + 0.001f) / Shoves, hand = Mathf.Max(0f, Hands().y);
        push = Mathf.Min(1f, Mathf.Max(knock, push - PushesBack * delta) + hand / (Shove * Shoves));
        float next = Mathf.Floor(push * Shoves + 0.001f) / Shoves;
        if (next <= knock) return;
        Sound("Wood knock", Holes[now].position, 0.7f, 0.8f + 0.15f * next);
        Ask(new SortAsk { What = SortWish.Push, Which = now, Into = next });
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        for (int i = 0; i < Books; i++) Move(i, delta);
        if (State.Burps > burps && isShown) Sound("Case spits", Case.position + Vector3.up * 0.8f);
        burps = State.Burps;
        bool isDone = IsDone;
        if (Candle.activeSelf != isDone) Candle.SetActive(isDone);
        Lamp.intensity = Mathf.MoveTowards(Lamp.intensity, isDone ? 2.4f + 0.3f * Mathf.PerlinNoise(Time.time * 2f, 7f) : 0f, 3f * delta);
        if (IsOpen && Array.IndexOf(State.By, Me) >= 0) Dim.Show(0.25f, new Color(0.85f, 0.9f, 1f));
        if (isNamed != isDone) Name(isDone);
        isShown = KnowsAll;
    }

    void Move(int i, float delta)
    {
        Flight flight = flights[i];
        Transform book = Covers[i], room = Room.transform;
        bool isDealt = i < State.In.Length, isIn = isDealt && State.In[i];
        int by = isDealt ? State.By[i] : -1;
        Vector3 lies = isDealt ? State.At[i] : InRoom(Lies[i]);
        if (flight.IsIn != isIn || flight.By != by || flight.At != lies)
        {
            bool isSeen = isShown && IsHeard, isMoved = !(isIn && flight.IsIn);
            if (isSeen && isIn && !flight.IsIn) Sound("Book shuts", Holes[i].position, 0.6f, 1.2f);
            else if (isSeen && by >= 0 && !isIn) Sound("Paper rustles", book.position, 0.7f);
            (flight.IsIn, flight.By, flight.At, flight.From, flight.Turn) = (isIn, by, lies, InRoom(book), Quaternion.Inverse(room.rotation) * book.rotation);
            if (isMoved) flight.Much = isSeen ? 0f : 1f;
            Solids[i].enabled = by < 0 && !isIn;
        }
        flight.Much = Mathf.MoveTowards(flight.Much, 1f, delta / Flies);
        flight.Into = i == pushes ? push : Mathf.Lerp(flight.Into, isIn ? State.Into[i] : 0f, isShown ? ChoreKit.Near(12f, delta) : 1f);
        float into = Mathf.SmoothStep(0f, 1f, flight.Much);
        Pose to = isIn ? new Pose(Holes[i].position + Holes[i].forward * (SticksOut * (1f - flight.Into)), Holes[i].rotation) : by >= 0 ? InHand(by) : new Pose(room.TransformPoint(lies), room.rotation * Quaternion.Euler(0f, isDealt ? State.Turn[i] : Lies[i].localEulerAngles.y, 0f) * Quaternion.Euler(0f, 0f, 90f));
        float arc = by >= 0 ? 0f : 0.45f * Mathf.Sin(into * Mathf.PI);
        book.SetPositionAndRotation(Vector3.Lerp(room.TransformPoint(flight.From), to.position, into) + Vector3.up * arc, Quaternion.Slerp(room.rotation * flight.Turn, to.rotation, into));
        if (by < 0) return;
        if (isIn) ChoreHands.Now.Put(by, 1, book, new Vector3(0f, 0.15f, 0.015f), ChoreHands.Flat(1, Vector3.up, Vector3.back), false);
        else ChoreHands.Now.Put(by, 0, book, new Vector3(0.02f, 0.09f, -0.09f), Quaternion.Euler(0f, 90f, 90f), true);
    }

    // Its back with the bands to his own eyes, low on the left.
    static Pose InHand(int body)
    {
        Transform eye = Crew.Now.Bodies[body].Eye;
        return new Pose(eye.TransformPoint(-0.19f, -0.4f, 0.32f), eye.rotation * Quaternion.Euler(-14f, 168f, 0f));
    }

    // Down the four backs stands the name of whoever looks at them.
    void Name(bool isThere)
    {
        isNamed = isThere;
        // What the hand cannot write is left out, and é becomes E.
        string name = new string(NameOf(Me).Normalize(NormalizationForm.FormD).ToUpperInvariant().Where(Ink.Knows).ToArray());
        for (int i = 0; i < Books; i++)
        {
            Names[i].gameObject.SetActive(isThere);
            if (!isThere) continue;
            int from = Mathf.CeilToInt(name.Length * i / (float)Books), to = Mathf.CeilToInt(name.Length * (i + 1) / (float)Books);
            var ink = new Ink(i + 1);
            float size = Mathf.Min(0.0085f, 0.3f / (Mathf.Max(1, to - from) * Ink.LineHigh));
            for (int k = from; k < to; k++) ink.Write(new Pen { Color = Color.white, Wide = 1f }, name[k].ToString(), new Vector2(-0.04f, 0.32f - (k - from) * Ink.LineHigh * size), size, 0.08f, true);
            Names[i].sharedMesh = ink.ToMesh(Names[i].sharedMesh);
        }
    }

    protected override void Finished()
    {
        Sound("Lid shuts", Case.position + Vector3.up, 0.8f);
        Sound("Whisper beside", Case.position + Vector3.up * 1.3f, 0.6f);
    }
}
