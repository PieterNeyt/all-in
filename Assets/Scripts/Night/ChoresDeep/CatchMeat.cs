using System;
using UnityEngine;

[Serializable]
public class MeatState : HeldState
{
    // Of every piece: where it is in the room, where it looks, who has it or -1, and whether it is in the pot.
    public Vector3[] At = new Vector3[0];
    public float[] Turn = new float[0];
    public int[] By = new int[0];
    public int In;
    // How far the lid is up, whether the stick stands under it, and how often it fell.
    public float Open;
    public bool IsPropped;
    public int Falls;
}

// The kitchen, together: the meat walks away. One drives it into a corner, grabs it and throws it in the pot, the other one holds the lid. Alone there is a stick for the lid. The last piece still waves.
[DefaultExecutionOrder(27)]
public class CatchMeat : HeldChore<MeatState>
{
    public const int Lid = 0, Pieces = 3, Pot = Pieces + 1;
    // Metres and seconds. It is slower than whoever walks, and has to stand still now and then.
    const float Flees = 1.9f, Strolls = 0.5f, Afraid = 2.8f, Grabs = 1.5f, StepsEvery = 0.1f, Runs = 2.6f, Pants = 1.1f, Clear = 0.35f, FromDoor = 1.6f;
    const float ToOpen = 40f, OpenEnough = 0.6f, LidLifts = 50f, BangHeard = 14f, Flies = 0.5f, Waves = 2.8f, Escapes = 0.4f;

    public Transform[] Meat;
    public Transform LidPart, Stick, StandLid, Mouth;
    // On the floor of the room, where they run about when it begins.
    public Vector3[] Starts;

    readonly float[] tired = new float[Pieces], hops = new float[Pieces], flown = new float[Pieces];
    readonly bool[] wasIn = new bool[Pieces], wasHeld = new bool[Pieces];
    float untilStep, lift, shownOpen, sinceDone = 100f, untilSqueal;
    int falls = -1, lastIn = -1;
    bool isShown;
    Collider[] touches;

    void Awake() => touches = Array.ConvertAll(Meat, m => m.GetComponentInChildren<Collider>(true));

    protected override int Handles => 1;
    protected override Vector3 Stand(int handle) => InRoom(StandLid);

    static bool Has(int bits, int i) => (bits >> i & 1) != 0;
    bool IsAlone => !Chores.Now.NeedsTwo(Chore.Task);
    bool IsUp => State.IsPropped || State.Open > OpenEnough;
    int Carried(int body) => State.IsOn ? Array.IndexOf(State.By, body) : -1;

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        (State.At, State.Turn, State.By) = ((Vector3[])Starts.Clone(), new float[Pieces], new int[Pieces]);
        Array.Fill(State.By, -1);
        State.In = (1 << Mathf.FloorToInt(much * Pieces + 0.01f)) - 1;
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.What == HeldWish.Move)
        {
            if (State.Hold[Lid] == body) State.Open = Mathf.Clamp01(ask.To);
            return;
        }
        if (ask.Which == Lid)
        {
            if (IsAlone && State.Hold[Lid] < 0 && CanWork(body, Stand(Lid), Reach)) (State.IsPropped, State.Open) = (true, 1f);
            return;
        }
        int has = Carried(body);
        if (ask.Which == Pot)
        {
            if (has < 0 || !IsUp || !CanWork(body, InRoom(Mouth), Reach)) return;
            State.By[has] = -1;
            State.In |= 1 << has;
            int done = 0;
            for (int i = 0; i < Pieces; i++) if (Has(State.In, i)) done++;
            State.Much = done / (float)Pieces;
            return;
        }
        int piece = ask.Which - 1;
        if (piece < 0 || piece >= Pieces || has >= 0 || Has(State.In, piece) || State.By[piece] >= 0 || !CanWork(body, State.At[piece], Grabs + Escapes)) return;
        State.By[piece] = body;
    }

    protected override void Dropped(int handle)
    {
        if (State.IsPropped) return;
        bool wasUp = IsUp;
        State.Open = 0f;
        if (!wasUp) return;
        State.Falls++;
        Blunder(Stand(Lid), BangHeard);
    }

    protected override void Go(float delta)
    {
        for (int i = 0; i < Pieces; i++) tired[i] += delta;
        if ((untilStep -= delta) > 0f) return;
        untilStep = StepsEvery;
        for (int i = 0; i < Pieces; i++)
        {
            if (Has(State.In, i)) continue;
            int by = State.By[i];
            if (by < 0) Run(i);
            else if (CanWork(by, Vector3.zero, float.PositiveInfinity)) State.At[i] = Crew.Now.At(by).At;
            else State.By[i] = -1;
        }
        Changed();
    }

    // Away from whoever is nearest: the step after which he is furthest. In a corner there is none.
    void Run(int i)
    {
        Vector3 at = State.At[i], from = Vector3.zero;
        float near = float.MaxValue;
        foreach (int body in Crew.Now.Playing)
        {
            if (!CanWork(body, at, Afraid)) continue;
            float far = Vector3.Distance(Crew.Now.At(body).At, at);
            if (far < near) (near, from) = (far, Crew.Now.At(body).At);
        }
        bool isAfraid = near < Afraid;
        if (tired[i] > Runs + Pants) tired[i] = 0f;
        if (isAfraid && tired[i] > Runs) return;
        float step = (isAfraid ? Flees : Strolls) * StepsEvery, best = isAfraid ? near : -1f, turn = State.Turn[i];
        Vector3 to = at;
        for (int k = 0; k < 9; k++)
        {
            // Rather straight on: that looks as if it knows where it is going.
            float way = State.Turn[i] + (k + 1) / 2 * (k % 2 == 0 ? 42f : -42f);
            Vector3 next = at + Quaternion.Euler(0f, way, 0f) * Vector3.forward * step;
            if (!MayStand(next + Quaternion.Euler(0f, way, 0f) * Vector3.forward * 0.15f)) continue;
            float worth = isAfraid ? Vector3.Distance(next, from) : 1f - 0.1f * k;
            if (worth <= best + 0.001f) continue;
            (best, to, turn) = (worth, next, way);
        }
        (State.At[i], State.Turn[i]) = (to, turn + (isAfraid ? 0f : UnityEngine.Random.Range(-14f, 14f)));
    }

    // Not through a door either.
    bool MayStand(Vector3 at)
    {
        foreach (Room.Port port in Room.Ports) if (Vector3.Distance(InRoom(port.At), at) < FromDoor) return false;
        return House.Now.Ground(Chore.Room).Stands(at, Clear, out _);
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        if (handle == Lid) return State.IsPropped || !MayGrab(Lid) || Carried(Me) >= 0 ? "" : Mine == Lid ? "Keep the lid up" : IsAlone ? "Put a stick under the lid" : "Lift the lid";
        if (handle == Pot) return Carried(Me) < 0 ? "" : IsUp ? "Throw it in" : Prompts.No("The lid is shut");
        int piece = handle - 1;
        return Mine >= 0 || Carried(Me) >= 0 || Has(State.In, piece) || State.By[piece] >= 0 || !CanWork(Me, State.At[piece], Grabs) ? "" : Free("Grab it");
    }

    public override HandMove MoveOf(int handle) => handle != Lid || IsAlone ? HandMove.None : Mine == Lid ? HandMove.Up : HandMove.Hold;

    public override bool IsHeldAt(int handle) => handle == Lid && (!IsAlone || Mine == Lid);

    public override void Use(int handle)
    {
        if (PromptOf(handle) is string prompt && (prompt == "" || Prompts.IsRefusal(prompt))) return;
        if (IsHeldAt(handle)) base.Use(handle);
        else Say(HeldWish.Step, handle);
    }

    protected override void Grabbed(int handle) => lift = 0f;

    protected override void Handle(float delta)
    {
        if (Mine != Lid) return;
        Lead(StandLid.position, null, delta);
        lift = Mathf.Clamp01(lift + Hands().y / ToOpen);
        if (MayTell()) Say(HeldWish.Move, Lid, lift);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        bool isOn = State.IsOn && State.At.Length == Pieces;
        sinceDone += delta;
        bool isWaving = IsDone && sinceDone < Waves;
        float open = isWaving ? 0.75f : !IsOpen ? 0f : State.IsPropped ? 1f : Mine == Lid ? lift : State.Open;
        shownOpen = Mathf.Lerp(shownOpen, open, ChoreKit.Near(open < shownOpen ? 22f : 12f, delta));
        LidPart.localRotation = Quaternion.Euler(-LidLifts * shownOpen, 0f, 0f);
        Set(Stick, IsOpen && State.IsPropped);
        for (int i = 0; i < Pieces; i++) Piece(i, isOn, isWaving, delta);
        if (IsOpen && Holder(Lid) >= 0) for (int hand = 0; hand < 2; hand++) ChoreHands.Now.Put(Holder(Lid), hand, LidPart, new Vector3(hand == 0 ? 0.1f : -0.1f, 0.03f, 0.78f), ChoreHands.Flat(hand, new Vector3(0f, 0.3f, -1f), Vector3.up), false);
        if (falls >= 0 && State.Falls > falls) Sound("Chore lid bangs", Mouth.position, 1f);
        falls = Counted(State.Falls);
        if (IsOpen) Light.Show(0.2f, new Color(1f, 0.82f, 0.66f));
        isShown = isOn && KnowsAll && IsHeard;
    }

    void Piece(int i, bool isOn, bool isWaving, float delta)
    {
        Transform meat = Meat[i];
        bool isIn = isOn && Has(State.In, i), isLast = i == lastIn;
        if (isIn && !wasIn[i]) (flown[i], lastIn) = (isShown ? 0f : Flies, i);
        if (isShown && isOn && State.By[i] >= 0 && !wasHeld[i]) Sound("Chore meat squeals", meat.position, 0.9f);
        (wasIn[i], wasHeld[i]) = (isIn, isOn && State.By[i] >= 0);
        flown[i] += delta;
        // Solid in his own arms it pushes him through the wall.
        touches[i].enabled = !isOn || State.By[i] < 0;
        if (isIn && !isWaving && flown[i] < Flies && flown[i] + delta >= Flies) Sound("Chore soup slops", Mouth.position, 1f);
        // Still upside down in it, and it says goodbye.
        bool isOut = isWaving && isLast;
        Set(meat, isOn && (!isIn || flown[i] < Flies || isOut));
        if (!isOn || State.By[i] >= 0) return;
        if (isOut)
        {
            float sinks = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Waves - 0.8f, Waves - 0.1f, sinceDone));
            meat.SetPositionAndRotation(Mouth.position + Vector3.up * (0.42f - 0.6f * sinks), Mouth.rotation * Quaternion.Euler(180f, 0f, 24f * Mathf.Sin(sinceDone * 9f)));
            return;
        }
        if (isIn)
        {
            float t = Mathf.Clamp01(flown[i] / Flies);
            if (t < 1f) meat.position = Vector3.Lerp(meat.position, Mouth.position, t) + Vector3.up * (0.03f * (1f - t));
            return;
        }
        Vector3 to = World(State.At[i]), before = meat.position;
        float near = isShown && (to - before).sqrMagnitude < 4f ? ChoreKit.Near(10f, delta) : 1f;
        Vector3 flat = Vector3.Lerp(new Vector3(before.x, to.y, before.z), to, near);
        float went = near < 1f ? Vector3.Distance(new Vector3(before.x, to.y, before.z), flat) : 0f, was = hops[i];
        hops[i] += went * 9f;
        // On its one foot, and out of breath when it stands.
        bool isStill = went < 0.002f;
        float hop = Mathf.Abs(Mathf.Sin(hops[i])), breath = isStill ? 0.05f * Mathf.Sin(Time.time * 9f + i) : 0f;
        meat.SetPositionAndRotation(flat + Vector3.up * (0.09f * hop), Room.transform.rotation * Quaternion.Euler(10f * hop, State.Turn[i], 8f * Mathf.Sin(hops[i])));
        meat.localScale = new Vector3(1f - breath, 1f + breath, 1f - breath);
        if (IsOpen && Mathf.FloorToInt(hops[i] / Mathf.PI) != Mathf.FloorToInt(was / Mathf.PI)) Sound("Chore meat hops", meat.position, 0.6f, 0.9f + 0.12f * i);
    }

    // It kicks.
    void LateUpdate()
    {
        for (int i = 0; IsOpen && i < Pieces; i++)
        {
            int by = State.By[i];
            if (by < 0 || !Crew.Now.IsPlaying(by) || !IsHeard) continue;
            Meat[i].localScale = Vector3.one;
            ChoreCarry.Before(by, Meat[i], Quaternion.Euler(-70f + 9f * Mathf.Sin(Time.time * 21f), 0f, 7f * Mathf.Sin(Time.time * 17f)), 0.42f, 0.3f, 0.12f, 0.1f);
            if ((untilSqueal -= Time.deltaTime) > 0f) continue;
            untilSqueal = 2.6f;
            Sound("Chore meat squeals", Meat[i].position, 0.5f, 1.15f);
        }
    }

    protected override void Finished()
    {
        sinceDone = 0f;
        Sound("Chore soup slops", Mouth.position, 1f);
    }
}
