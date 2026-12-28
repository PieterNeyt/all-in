using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class LayState : HeldState
{
    // A bit for every place that is laid and every guest that sits there, and for every body with a plate in its hands.
    public int Laid, Seated, Carries;
    // The places in the order in which they want to eat.
    public int[] Order = new int[0];
    // How many fell.
    public int Broken, BrokenBy;
}

// The dining hall, alone: a full plate for each of three dead guests. It slops when you hurry, and only whoever keeps running drops it. Their cards say who eats after whom, and whoever is served too early throws his plate off the table. One of the cards is yours.
[DefaultExecutionOrder(27)]
public class LayTable : HeldChore<LayState>
{
    const int Stack = 0, Guests = 3, Fell = 4;
    const float LayHeard = 4f, BreakHeard = 14f, RattleEvery = 1.1f;
    // How fast a plate starts to slide, and how fast it lies still again.
    const float ByRunning = 0.42f, ByTurning = 1f / 900f, Settles = 0.22f, Runs = 3.1f, Tilts = 16f;
    // From the eyes: how low and how far, for yourself and for the others.
    const float Low = 0.44f, Ahead = 0.3f, LowSeen = 0.62f, Looks = 24f, ComesAfter = 5f;
    // On the first two cards. The third says who looks at it.
    static readonly string[] Dead = { "Mr. Bones", "Aunt Maud" };
    public const float CardWide = 0.2f;

    public Transform[] Plates, Places, Sheets, Settings, Held;
    // What stood on the table since that evening, and goes for the new plate.
    public GameObject[] Old;
    public Transform[] Flames;
    // On every card, and with what it is written.
    public MeshFilter[] Names;
    public Material Clay;

    readonly float[] late = new float[Guests], turned = new float[Guests];
    float wobble, untilRattle, lastTurn;
    int broken = -1, laid = -1, written = -1;
    int[] writtenFor;

    protected override int Handles => 0;
    protected override Vector3 Stand(int handle) => InRoom(handle == Stack ? Plates[1] : Places[handle - 1]);

    void Awake()
    {
        foreach (MeshFilter name in Names) name.GetComponent<MeshRenderer>().sharedMaterial = Clay;
    }

    static string NameAt(int place) => place < Dead.Length ? Dead[place] : NameOf(Me);

    // Who sits there, and below it when he wants to eat.
    void Write(int card)
    {
        int when = Array.IndexOf(State.Order, card);
        var ink = new Ink(300 + card);
        Line(ink, NameAt(card), 0.0068f, 0.014f);
        Line(ink, when == 0 ? $"before {NameAt(State.Order[2])}" : $"after {NameAt(State.Order[when - 1])}", 0.0052f, -0.016f);
        Names[card].sharedMesh = ink.ToMesh(Names[card].sharedMesh);
    }

    static void Line(Ink ink, string text, float most, float high)
    {
        string words = string.Concat(text.Where(l => l == ' ' || Ink.Knows(l)));
        float size = Mathf.Min(most, CardWide * 0.88f / Mathf.Max(1f, Ink.Wide(words)));
        ink.Write(Pen.Host, words, new Vector2(-Ink.Wide(words) * size / 2f, high + Ink.TallMiddle * size), size, 1f);
    }

    static bool Has(int bits, int i) => (bits >> i & 1) != 0;
    bool Carries(int body) => State.IsOn && Has(State.Carries, body);

    protected override void Begin(float much)
    {
        int done = Mathf.FloorToInt(much * Guests + 0.01f);
        System.Random dice = Dice();
        State.Order = Enumerable.Range(0, Guests).OrderBy(_ => dice.Next()).ToArray();
        for (int i = 0; i < done; i++) State.Laid |= 1 << State.Order[i];
        State.Seated = (1 << Guests) - 1;
    }

    public override bool IsHeldAt(int handle) => false;
    public override void LetGo(int handle) { }

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        if (handle == Stack) return Carries(Me) ? "" : Free("Take a full plate");
        int place = handle - 1;
        if (Has(State.Laid, place) || !Has(State.Seated, place)) return "";
        return Carries(Me) ? "Serve the guest, in the order of the cards" : Prompts.No("Waits for a full plate");
    }

    public override HandMove MoveOf(int handle) => handle == Stack && !Carries(Me) ? HandMove.Walk : HandMove.None;

    public override void Use(int handle)
    {
        if (PromptOf(handle) is string prompt && (prompt == "" || Prompts.IsRefusal(prompt))) return;
        if (handle == Stack) (wobble, lastTurn) = (0f, Crew.Now.Mine.transform.eulerAngles.y);
        else Noise(LayHeard);
        Say(HeldWish.Step, handle);
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.Which == Fell)
        {
            if (!Carries(body)) return;
            State.Carries &= ~(1 << body);
            (State.Broken, State.BrokenBy) = (State.Broken + 1, body);
            Blunder(Crew.Now.At(body).At, BreakHeard);
            return;
        }
        if (ask.Which < 0 || ask.Which > Guests || !CanWork(body, Stand(ask.Which), Reach)) return;
        if (ask.Which == Stack)
        {
            State.Carries |= 1 << body;
            return;
        }
        int place = ask.Which - 1;
        if (!Carries(body) || Has(State.Laid, place) || !Has(State.Seated, place)) return;
        State.Carries &= ~(1 << body);
        int served = CountLaid();
        if (State.Order[served] != place)
        {
            (State.Broken, State.BrokenBy) = (State.Broken + 1, body);
            Blunder(Stand(ask.Which), BreakHeard);
            return;
        }
        State.Laid |= 1 << place;
        State.Much = (served + 1f) / Guests;
    }

    protected override void Go(float delta)
    {
        for (int body = 0; body < Crew.Most; body++)
        {
            if (!Carries(body) || CanWork(body, Vector3.zero, float.PositiveInfinity)) continue;
            State.Carries &= ~(1 << body);
            Changed();
        }
    }

    // The plate in your own hands.
    protected override void Handle(float delta)
    {
        if (!Carries(Me)) return;
        Player me = Crew.Now.Mine;
        float turn = me.transform.eulerAngles.y, speed = new Vector2(me.Speed.x, me.Speed.z).magnitude;
        float shakes = (speed > Runs ? ByRunning * delta : 0f) + Mathf.Abs(Mathf.DeltaAngle(lastTurn, turn)) * ByTurning;
        lastTurn = turn;
        wobble = Mathf.Max(0f, wobble + shakes - Settles * delta);
        untilRattle -= delta;
        if (wobble > 0.35f && untilRattle <= 0f)
        {
            untilRattle = RattleEvery;
            Sound("Chore plate rattles", me.Eye.position, 0.7f);
        }
        if (wobble < 1f) return;
        wobble = 0f;
        Say(HeldWish.Step, Fell);
    }

    protected override void Show(float delta)
    {
        bool isOpen = IsOpen, isOver = IsDone;
        int out_ = 0;
        for (int body = 0; body < Crew.Most; body++) if (Carries(body)) out_++;
        for (int i = 0; i < Plates.Length; i++) Set(Plates[i], isOpen && i < Plates.Length - CountLaid() - out_);
        for (int i = 0; i < Guests; i++)
        {
            bool isLaid = State.IsOn && Has(State.Laid, i);
            Set(Settings[i], isLaid);
            if (Old[i].activeSelf == isLaid) Old[i].SetActive(!isLaid);
            Sit(i, delta);
        }
        if (isOpen || isOver) Flicker();
        if (isOpen) Light.Show(0.12f + 0.38f * State.Much, new Color(1f, 0.86f, 0.74f));
        for (int i = 0; i < Guests; i++) Set(Names[i].transform.parent, State.IsOn && Has(State.Seated, i));
        if (State.IsOn && State.Order.Length == Guests && (written != Me || writtenFor == null || !writtenFor.SequenceEqual(State.Order)))
        {
            (written, writtenFor) = (Me, State.Order);
            for (int i = 0; i < Guests; i++) Write(i);
        }
        Hear();
    }

    int CountLaid()
    {
        int count = 0;
        for (int i = 0; i < Guests; i++) if (State.IsOn && Has(State.Laid, i)) count++;
        return count;
    }

    // Nobody sees them sit down, nor turn to you.
    void Sit(int i, float delta)
    {
        bool isWanted = State.IsOn && Has(State.Seated, i), isThere = Sheets[i].gameObject.activeSelf;
        bool isSeen = House.Now.IsPlaced(Chore.Room) && Vector3.Angle(Crew.Now.View.transform.forward, Sheets[i].position + Vector3.up - Crew.Now.View.transform.position) < 55f;
        late[i] = isWanted && !isThere ? late[i] + delta : 0f;
        if (isWanted != isThere && (!isSeen || !isWanted || late[i] > ComesAfter || laid < 0))
        {
            Set(Sheets[i], isWanted);
            if (isWanted && laid >= 0) Sound("Chair scrapes", Sheets[i].position, 0.5f, 0.8f);
        }
        if (isSeen || !isWanted) return;
        // Served, he bends over his plate. The others follow whoever plays here.
        Vector3 to = Sheets[i].parent.InverseTransformPoint(Crew.Now.Mine.transform.position);
        bool isServed = Has(State.Laid, i);
        turned[i] = isServed ? 0f : Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Looks, Looks);
        Sheets[i].localRotation = Quaternion.Euler(isServed ? 13f : 0f, turned[i], 0f);
    }

    void Flicker()
    {
        for (int i = 0; i < Flames.Length; i++)
        {
            float lick = Mathf.PerlinNoise(Time.time * 5f, i * 5f);
            Flames[i].localScale = new Vector3(1.05f - lick * 0.15f, 0.8f + lick * 0.45f, 1.05f - lick * 0.15f);
        }
    }

    void Hear()
    {
        int now = State.IsOn ? State.Laid : 0;
        if (laid >= 0 && (now & ~laid) != 0)
            for (int i = 0; i < Guests; i++) if (Has(now & ~laid, i)) Sound("Chore plate set down", Settings[i].position, 0.9f);
        laid = Counted(now);
        if (broken >= 0 && State.Broken > broken && Crew.Now.IsPlaying(State.BrokenBy)) Sound("Chore plate breaks", Crew.Now.Bodies[State.BrokenBy].transform.position + Vector3.up * 0.3f, 1f);
        broken = Counted(State.Broken);
    }

    // After everybody has moved.
    void LateUpdate()
    {
        for (int body = 0; body < Held.Length; body++)
        {
            bool isThere = IsOpen && Carries(body) && Crew.Now.IsPlaying(body) && !Crew.Now.IsGone(body) && IsHeard;
            Set(Held[body], isThere);
            if (!isThere) continue;
            Player who = Crew.Now.Bodies[body];
            bool isMine = body == Me;
            Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f);
            Vector3 at = who.Eye.position + heading * new Vector3(0f, 0f, Ahead) + Vector3.down * (isMine ? Low : LowSeen);
            float shake = isMine ? wobble : new Vector2(who.Speed.x, who.Speed.z).magnitude > Runs ? 0.5f : 0f, t = Time.time * 17f;
            Held[body].SetPositionAndRotation(at, heading * Quaternion.Euler(Mathf.Sin(t) * Tilts * shake, 0f, Mathf.Cos(t * 0.83f) * Tilts * shake));
            for (int hand = 0; hand < 2; hand++)
            {
                float side = hand == 0 ? -1f : 1f;
                ChoreHands.Now.Put(body, hand, Held[body], new Vector3(side * 0.125f, -0.006f, -0.02f), ChoreHands.Flat(hand, new Vector3(-side * 0.35f, 0f, 0.94f), Vector3.up), false);
            }
        }
    }
}
