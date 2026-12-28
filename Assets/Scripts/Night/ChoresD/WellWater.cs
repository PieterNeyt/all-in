using System;
using UnityEngine;

// Whether something down there has hold of the bucket.
public enum Grasp : byte { NotYet, Holds, Gone }

[Serializable]
public class WellState : HeldState
{
    // How high the bucket hangs, from the water (0) to the rim (1), and how much is still in it.
    public float Up, Left;
    // Who has it in his arms, or -1. How many buckets the roots had, and how often it went too fast.
    public int Carrier = -1, Poured, Spills;
    public Grasp Grasp;
}

// The orangery, together: one hauls a bucket out of the well, hand over hand, the other carries it to the roots and pours slowly. The second time something holds on to it. Alone it is a walk.
[DefaultExecutionOrder(27)]
public class WellWater : HeldChore<WellState>
{
    public const int Rope = 0, Pour = 1, Bucket = 2;
    // Of the bucket, from its middle: where the rope is tied, its edge and how far that is.
    public const float TiedAt = 0.3f, LipHigh = 0.14f, LipFar = 0.16f;
    const int Buckets = 3, Strokes = 6;
    // Degrees of the mouse for one stroke, and to turn the bucket over.
    const float ToStroke = 26f, ToTilt = 60f;
    // Seconds for a whole bucket at the best tilt; from where water comes, and what is too much.
    const float Empties = 4.2f, Runs = 0.25f, TooMuch = 0.86f, Stunned = 0.9f, SpillHeard = 14f;
    // How high it is when it is held, and how many strokes until it lets go.
    const float HeldAt = 0.6f, LetsGoAfter = 2.5f;
    const int Rows = 8;
    static readonly Color Hemp = new Color(0.3f, 0.23f, 0.13f);

    // Of the well, on the floor in its middle: x to the right of whoever hauls, z away from him.
    public Transform Well, Pulley, Hauls, Pours, Roots, Pail, Water, Stream, Arm, Lash, Flowers;
    // In places of the well: the bucket on the rim, and how low the water is.
    public Vector3 Rim;
    public float Deep, PulleyHigh, PulleySize;
    public MeshFilter Line;

    RopeMesh rope;
    float reach, up, strain, tilt, stunned, shownUp, shownTilt, lash = 10f;
    int spills = -1, strokes = -1, grasp = -1, carrier = -1;

    protected override int Handles => 2;
    protected override Vector3 Stand(int handle) => InRoom(handle == Pour ? Pours : Hauls);

    void Awake()
    {
        rope = new RopeMesh(new[] { (Rows, 5, Hemp), (Rows, 5, Hemp) }, new Bounds(Vector3.zero, Vector3.one * 8f));
        Line.sharedMesh = rope.Mesh;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (rope != null) Destroy(rope.Mesh);
    }

    bool IsIn(int body) => State.Carrier == body;
    bool IsOnRim => State.Carrier < 0 && State.Up >= 1f;
    bool IsEmpty => State.Left <= 0f;

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        State.Poured = Mathf.FloorToInt(much * Buckets + 0.01f);
        State.Left = 1f;
        State.Grasp = State.Poured > 1 ? Grasp.Gone : Grasp.NotYet;
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.Which == Bucket)
        {
            if (!CanWork(body, Stand(Rope), Reach)) return;
            if (IsOnRim) State.Carrier = body;
            else if (IsIn(body)) Back();
            return;
        }
        if (ask.Which is < 0 or > 1 || State.Hold[ask.Which] != body) return;
        if (ask.Which == Rope) Hauled(ask);
        else if (IsIn(body) && !IsEmpty) Emptied(ask);
    }

    void Hauled(HeldAsk ask)
    {
        if (ask.What == HeldWish.Step)
        {
            if (State.Grasp == Grasp.Holds) State.Grasp = Grasp.Gone;
            return;
        }
        if (State.Carrier >= 0 || State.Grasp == Grasp.Holds) return;
        State.Up = Mathf.Max(State.Up, Mathf.Clamp01(ask.To));
        if (State.Grasp == Grasp.NotYet && State.Poured == 1 && State.Up >= HeldAt) (State.Up, State.Grasp) = (HeldAt, Grasp.Holds);
    }

    void Emptied(HeldAsk ask)
    {
        if (ask.What == HeldWish.Step)
        {
            State.Spills++;
            Blunder(Stand(Pour), SpillHeard);
            return;
        }
        State.Left = Mathf.Min(State.Left, Mathf.Clamp01(ask.To));
        State.Much = Mathf.Max(State.Much, Mathf.Clamp01((State.Poured + 1f - State.Left) / Buckets));
        if (!IsEmpty) return;
        State.Poured++;
        // Nobody can hang it back once the task is done.
        if (State.Poured == Buckets) Back();
    }

    // Full on the rim, or empty down to the water.
    void Back()
    {
        (State.Carrier, State.Up) = (-1, IsEmpty ? 0f : 1f);
        if (IsEmpty) State.Left = 1f;
    }

    protected override void Go(float delta)
    {
        if (State.Carrier < 0 || CanWork(State.Carrier, Vector3.zero, float.PositiveInfinity)) return;
        Back();
        Changed();
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        if (handle == Bucket) return IsOnRim ? Free("Take the bucket") : !IsIn(Me) ? "" : IsEmpty ? "Hang it on the rope" : "Put it back";
        if (!MayGrab(handle)) return "";
        if (handle == Pour) return !IsIn(Me) ? Prompts.No("The roots are dry") : IsEmpty ? Prompts.No("Empty. Back to the well") : Mine != Pour ? "Water the roots" : tilt > 0.65f ? "Slowly" : "Pour it out";
        if (State.Carrier >= 0 || State.Up >= 1f) return "";
        return Mine != Rope ? "Haul the bucket up" : State.Grasp == Grasp.Holds ? "Something holds it. Pull" : "Hand over hand";
    }

    public override HandMove MoveOf(int handle) => handle == Bucket ? HandMove.None : Mine != handle ? HandMove.Hold : handle == Pour ? HandMove.Down : HandMove.UpDown;
    public override bool IsHeldAt(int handle) => handle != Bucket;

    public override void Use(int handle)
    {
        if (PromptOf(handle) is string prompt && (prompt == "" || Prompts.IsRefusal(prompt))) return;
        if (handle == Bucket) Say(HeldWish.Step, Bucket);
        else base.Use(handle);
    }

    protected override void Grabbed(int handle) => (reach, up, strain, tilt, stunned) = (0.5f, State.Up, 0f, 0f, 0f);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        float hands = Hands().y;
        if (Mine == Rope) Haul(hands, delta);
        else Empty(hands, delta);
    }

    void Haul(float hands, float delta)
    {
        Lead(Hauls.position, Well.TransformPoint(0f, 1.15f, 0f), delta);
        if (State.Carrier >= 0 || State.Up >= 1f)
        {
            LetGo(Rope);
            return;
        }
        float before = reach;
        // Up the hands go free along the rope, down they take it along.
        reach = Mathf.Clamp01(reach + hands / ToStroke);
        float pulled = Mathf.Max(0f, before - reach);
        if (State.Grasp == Grasp.Holds)
        {
            up = HeldAt;
            strain += pulled;
            if (strain < LetsGoAfter) return;
            strain = 0f;
            Say(HeldWish.Step, Rope);
            return;
        }
        up = Mathf.Min(1f, up + pulled / Strokes);
        if (MayTell()) Say(HeldWish.Move, Rope, up);
    }

    void Empty(float hands, float delta)
    {
        Lead(Pours.position, Roots.position, delta);
        if (!IsIn(Me) || IsEmpty)
        {
            LetGo(Pour);
            return;
        }
        if ((stunned -= delta) > 0f)
        {
            tilt = Mathf.MoveTowards(tilt, 0f, 3f * delta);
            return;
        }
        tilt = Mathf.Clamp01(tilt - hands / ToTilt);
        if (tilt > TooMuch)
        {
            stunned = Stunned;
            Tell("Too fast", 1.2f);
            Say(HeldWish.Step, Pour);
            return;
        }
        if (tilt < Runs)
        {
            up = State.Left;
            return;
        }
        up = Mathf.Max(0f, up - delta / Empties * Mathf.InverseLerp(0f, 0.6f, tilt));
        if (MayTell()) Say(HeldWish.Move, Pour, up);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        BendOver(Mine == Pour ? Roots.position + Vector3.up * 0.5f : Well.TransformPoint(0f, 0.95f, 0f), Mine == Pour ? 0.5f : 0.85f, Mine == Pour ? 0.75f : 0.6f, delta);
        bool isHeld = IsOpen && State.Grasp == Grasp.Holds;
        Set(Pail, State.IsOn);
        Set(Line, State.IsOn);
        Set(Lash, State.IsOn);
        Set(Flowers, IsDone);
        Set(Arm, isHeld);
        if (!State.IsOn)
        {
            Set(Stream, false);
            return;
        }
        float goal = Mine == Rope ? Mathf.Max(up, State.Up) : State.Up;
        // Down it falls, up it goes as the hands go.
        shownUp = goal < shownUp - 0.5f ? Mathf.MoveTowards(shownUp, goal, 1.1f * delta) : Mathf.Lerp(shownUp, goal, ChoreKit.Near(9f, delta));
        Hear();
        Water.localPosition = new Vector3(0f, Mathf.Lerp(-0.1f, 0.075f, State.Left), 0f);
        Set(Water, State.Carrier < 0 ? shownUp > 0.03f && !IsDone : !IsEmpty);
        if (State.Carrier < 0) Hang(isHeld);
        Whip(delta);
        Pulley.localRotation = Quaternion.Euler(-shownUp * 720f, 0f, 0f);
        Tighten();
        if (IsOpen && (IsHeld(Rope) || State.Carrier >= 0)) Light.Show(isHeld ? 0.75f : 0.35f, isHeld ? new Color(0.6f, 0.9f, 0.8f) : new Color(0.8f, 0.9f, 1f));
    }

    void Hang(bool isHeld)
    {
        float over = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 1f, shownUp)), shakes = isHeld ? 0.02f * Mathf.Sin(Time.time * 31f) : 0f;
        Vector3 hangs = new Vector3(0.015f * Mathf.Sin(Time.time * 1.3f), Mathf.Lerp(Deep, Rim.y + 0.22f, shownUp / 0.95f) + shakes, PulleySize);
        Pail.SetPositionAndRotation(Well.TransformPoint(Vector3.Lerp(hangs, Rim, over)), Well.rotation * Quaternion.Euler(0f, 30f + 40f * Mathf.Sin(shownUp * 9f), 0f));
        Arm.SetPositionAndRotation(Pail.position + Vector3.down * 0.5f, Well.rotation * Quaternion.Euler(0f, 180f, 0f));
    }

    // The root that whips when it gets too much, and swells when it drinks.
    void Whip(float delta)
    {
        lash += delta;
        float whips = lash < 0.7f ? Mathf.Sin(lash / 0.7f * Mathf.PI) : 0f, thick = 1f + (Stream.gameObject.activeSelf ? 0.08f * Mathf.Sin(Time.time * 5f) : 0f);
        Lash.localRotation = Quaternion.Euler(-65f * whips, 25f * Mathf.Sin(lash * 14f) * whips, 0f);
        Lash.localScale = new Vector3(thick, thick, 1f);
    }

    // From the bucket over the pulley to the hands, or to the hook on the post.
    void Tighten()
    {
        bool isHauled = IsOpen && IsHeld(Rope);
        float hand = Mine == Rope ? reach : 0.5f + 0.5f * Mathf.Cos(shownUp * Strokes * 2f * Mathf.PI);
        Vector3 top = new Vector3(0f, PulleyHigh, 0f), grip = isHauled ? new Vector3(0f, Mathf.Lerp(0.95f, 1.3f, hand), -0.8f) : new Vector3(0.62f, 1.15f, -0.02f);
        Vector3 end = State.Carrier >= 0 || shownUp > 0.98f ? new Vector3(0f, 1.3f, PulleySize) : Well.InverseTransformPoint(Pail.TransformPoint(0f, TiedAt, 0f));
        for (int i = 0; i < Rows; i++)
        {
            // A quarter of the way it lies on the pulley.
            float t = i / (Rows - 1f), turn = Mathf.Clamp01(t * 4f) * Mathf.PI / 2f, down = Mathf.Clamp01((t - 0.25f) / 0.75f);
            Vector3 On(float side) => top + new Vector3(0f, Mathf.Cos(turn) * PulleySize, side * Mathf.Sin(turn) * PulleySize);
            rope.Cords[0].Path[i] = Vector3.Lerp(On(1f), end, down);
            rope.Cords[1].Path[i] = Vector3.Lerp(On(-1f), grip, down) + Vector3.down * ((isHauled ? 0f : 0.12f) * Mathf.Sin(down * Mathf.PI));
            rope.Cords[0].Wide[i] = rope.Cords[1].Wide[i] = 0.013f;
        }
        rope.Show();
        if (!isHauled) return;
        Vector3 along = (top - grip).normalized;
        for (int i = 0; i < 2; i++) ChoreHands.Now.Put(Mine == Rope ? Me : Holder(Rope), i, Well, grip + along * (i == 0 ? 0f : 0.14f), Around(along, Vector3.forward), true);
    }

    void Hear()
    {
        if (spills >= 0 && State.Spills > spills)
        {
            lash = 0f;
            Sound("Water spills", Roots.position, 1f);
        }
        spills = Counted(State.Spills);
        int stroke = Mathf.FloorToInt(shownUp * Strokes);
        if (strokes >= 0 && stroke > strokes && State.Carrier < 0)
        {
            Sound("Rope hauled", Well.TransformPoint(0f, 1.8f, 0f), 0.7f);
            if (stroke % 2 == 0) Sound("Bucket knocks", Pail.position, 0.5f);
        }
        strokes = Counted(stroke);
        if (grasp >= 0 && (int)State.Grasp > grasp) Sound(State.Grasp == Grasp.Holds ? "Well holds on" : "Well lets go", Pail.position, 1f);
        grasp = Counted((int)State.Grasp);
        if (carrier != State.Carrier) Sound(State.Carrier < 0 && State.Up < 1f ? "Bucket knocks" : "Bucket set down", Well.TransformPoint(Rim), 0.8f);
        carrier = State.Carrier;
    }

    // After everybody has moved.
    void LateUpdate()
    {
        int body = State.Carrier;
        bool isThere = IsOpen && body >= 0 && Crew.Now.IsPlaying(body) && !Crew.Now.IsGone(body) && IsHeard, isPouring = isThere && IsHeld(Pour);
        shownTilt = Mathf.Lerp(shownTilt, !isPouring ? 0f : body == Me ? tilt : 0.55f, ChoreKit.Near(12f, Time.deltaTime));
        bool isRunning = isPouring && shownTilt > Runs && !IsEmpty;
        Set(Stream, isRunning);
        if (!isThere) return;
        Player who = Crew.Now.Bodies[body];
        Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f);
        Vector3 held = isPouring ? Roots.position + Vector3.up * 0.62f - heading * Vector3.forward * 0.22f : who.Eye.position + heading * Vector3.forward * 0.42f + Vector3.down * (body == Me ? 0.52f : 0.66f);
        Pail.SetPositionAndRotation(held, heading * Quaternion.Euler(shownTilt * 105f, 0f, 0f));
        for (int hand = 0; hand < 2; hand++)
        {
            float side = hand == 0 ? -1f : 1f;
            ChoreHands.Now.Put(body, hand, Pail, new Vector3(side * 0.155f, 0f, 0f), ChoreHands.Flat(hand, Vector3.forward, new Vector3(-side, 0f, 0f)), false);
        }
        if (!isRunning) return;
        Vector3 from = Pail.TransformPoint(0f, LipHigh, LipFar), way = Roots.position - from;
        Stream.SetPositionAndRotation(from, Quaternion.LookRotation(way, heading * Vector3.forward));
        Stream.localScale = new Vector3(0.5f + shownTilt, 0.5f + shownTilt, way.magnitude);
        Mixer.Here.Keep("Water pours", Roots, 0.4f + 0.6f * shownTilt, 1.15f - 0.3f * shownTilt);
    }

    protected override void Finished() => Sound("Tree groans", Roots.position + Vector3.up, 0.8f, 1.25f);
}
