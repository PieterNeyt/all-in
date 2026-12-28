using System;
using UnityEngine;

[Serializable]
public class HoistState : HeldState
{
    // How often every rope was pulled, and how often one side came too high.
    public int[] Pulls = new int[2];
    public int Crashes;
}

// The ballroom, together: a rope on both sides, pulled like that of a bell. One long pull, and it takes your hands up again by itself. The chandelier has to stay level, so alone it is a walk.
[DefaultExecutionOrder(27)]
public class HoistChandelier : HeldChore<HoistState>
{
    public const int Each = 6, Ahead = 2;
    // Of the chandelier, from the middle of its hoop: how far to the side the ropes are tied.
    public const float TiedAt = 1.15f;
    // How high the hoop hangs: above everybody's head, and where it belongs.
    public const float Low = 2.75f, High = 4.9f;
    // Degrees of the mouse for one pull, how fast the rope goes up by itself, and from where a pull counts.
    const float ToPull = 34f, Rises = 1.15f, Full = 0.88f;
    // Degrees: how crooked it hangs before anybody came, and for every pull that one side is ahead.
    const float Crooked = 9f, PerPull = 4f;
    const float CrashHeard = 18f, GripLow = 0.75f, GripHigh = 1.35f;
    // Seconds: he lets go, he lies there, and the candles come back.
    const float LetsGo = 0.8f, Gone = 2.2f, LightAgain = 3.4f;
    // From the floor to his hands, when he stands.
    const float Tall = 1.95f;
    const int Rows = 4;
    static readonly Color Hemp = new Color(0.27f, 0.2f, 0.11f);

    public Transform Chandelier, Guest;
    public Light Lamp;
    // Of both sides: the wool on the rope, whoever pulls, and the pulleys on the ceiling.
    public Transform[] Sallies, StandAt;
    public Vector3[] Outer, Inner;
    public MeshFilter Line;

    readonly float[] grips = { 0.6f, 0.6f };
    RopeMesh rope;
    float lampOver, hands, up, tilt, swings, looks, fell = 10f, falls;
    int pulls = -1, crashes = -1;
    bool isFull, hasHeardFall;

    protected override int Handles => 2;
    protected override Vector3 Stand(int handle) => InRoom(StandAt[handle]);

    void Awake()
    {
        rope = new RopeMesh(new[] { (Rows, 5, Hemp), (Rows, 5, Hemp) }, new Bounds(Vector3.up * 3.5f, new Vector3(16f, 9f, 4f)));
        Line.sharedMesh = rope.Mesh;
        lampOver = Lamp.transform.position.y - Chandelier.position.y;
        tilt = Crooked;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (rope != null) Destroy(rope.Mesh);
    }

    bool IsAhead(int side) => State.Pulls[side] - State.Pulls[1 - side] >= Ahead;
    bool IsUp(int side) => State.Pulls[side] >= Each;

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        int all = Mathf.RoundToInt(much * Each * 2);
        State.Pulls = new[] { (all + 1) / 2, all / 2 };
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.What != HeldWish.Step || ask.Which is < 0 or > 1 || State.Hold[ask.Which] != body || IsUp(ask.Which)) return;
        if (IsAhead(ask.Which))
        {
            State.Crashes++;
            Blunder(Vector3.zero, CrashHeard);
            return;
        }
        State.Pulls[ask.Which]++;
        State.Much = (State.Pulls[0] + State.Pulls[1]) / (Each * 2f);
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen || !MayGrab(handle) || IsUp(handle)) return "";
        if (IsAhead(handle)) return Prompts.No("It hangs crooked. The other rope first");
        return Mine != handle ? "Pull the chandelier up" : isFull ? "One long pull down" : "Let the rope go up";
    }

    public override HandMove MoveOf(int handle) => Mine != handle ? HandMove.Hold : isFull ? HandMove.Down : HandMove.None;

    public override void Use(int handle)
    {
        if (PromptOf(handle) is string prompt && prompt != "" && !Prompts.IsRefusal(prompt)) base.Use(handle);
    }

    protected override void Grabbed(int handle) => (hands, isFull) = (grips[handle], false);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        float down = Mathf.Max(0f, -Hands().y);
        Lead(StandAt[Mine].position, World(new Vector3(Outer[Mine].x, 1.9f, Outer[Mine].z)), delta);
        if (IsUp(Mine))
        {
            LetGo(Mine);
            return;
        }
        hands = Mathf.Clamp01(down > 0f ? hands - down / ToPull : hands + Rises * delta);
        if (hands >= Full) isFull = true;
        if (!isFull || hands > 0f) return;
        isFull = false;
        Say(HeldWish.Step, Mine);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        fell += delta;
        Set(Guest, State.IsOn && (!IsDone || fell < Gone));
        Hear();
        float goal = State.IsOn ? State.Much : 0f, before = up;
        up = Mathf.MoveTowards(up, goal, (State.IsOn ? 0.09f : 10f) * delta);
        bool isMoving = up != before && State.IsOn;
        float level = Mathf.SmoothStep(0f, 1f, up);
        float crooked = Crooked * (1f - level) + (State.IsOn ? PerPull * (State.Pulls[1] - State.Pulls[0]) : 0f);
        tilt = Mathf.Lerp(tilt, crooked, ChoreKit.Near(2.5f, delta));
        swings = Mathf.MoveTowards(swings, isMoving ? 0.25f : 0.08f, 0.35f * delta);
        Hang(delta);
        Pull(delta);
        if (isMoving && IsHeard) Mixer.Here.Keep("Chandelier rises", Chandelier, 0.6f);
        if (IsOpen && (IsHeld(0) || IsHeld(1))) Light.Show(0.25f, new Color(1f, 0.9f, 0.75f));
        // Dark when he hits the floor, and with the light he is gone.
        if (fell > LetsGo && fell < LightAgain) Light.Show(1f, Color.white);
    }

    void Hang(float delta)
    {
        Chandelier.localPosition = new Vector3(0f, Mathf.Lerp(Low, High, up), 0f);
        Chandelier.localRotation = Quaternion.Euler(6f * swings * Mathf.Sin(Time.time * 1.7f), 0f, tilt + 9f * swings * Mathf.Sin(Time.time * 1.3f));
        Vector3 lamp = Lamp.transform.position;
        Lamp.transform.position = new Vector3(lamp.x, Chandelier.position.y + lampOver, lamp.z);
        if (!Guest.gameObject.activeSelf) return;
        if (!IsDone || fell < LetsGo) (falls, Guest.position) = (0f, Chandelier.TransformPoint(0f, -0.3f, 0f));
        else
        {
            falls += 9.8f * delta;
            Vector3 at = Guest.localPosition - Vector3.up * falls * delta;
            if (at.y < Tall && !hasHeardFall)
            {
                hasHeardFall = true;
                Sound("He lands", World(Vector3.zero), 1f);
            }
            Guest.localPosition = new Vector3(at.x, Mathf.Max(Tall, at.y), at.z);
        }
        // From halfway he turns to whoever pulls.
        looks = Mathf.MoveTowards(looks, State.Much >= 0.5f ? 1f : 0f, 0.35f * delta);
        Vector3 way = Room.transform.InverseTransformPoint(Crew.Now.View.transform.position) - Guest.localPosition;
        float turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        Guest.localRotation = Quaternion.Euler(4f * Mathf.Sin(Time.time * 1.1f), Mathf.LerpAngle(180f + 14f * Mathf.Sin(Time.time * 0.6f), turn, Mathf.SmoothStep(0f, 1f, looks)), 3f * Mathf.Sin(Time.time * 0.9f));
    }

    void Pull(float delta)
    {
        for (int i = 0; i < 2; i++)
        {
            bool isPulled = IsOpen && IsHeld(i);
            // Of somebody else only that he pulls is known.
            float goal = Mine == i ? hands : isPulled ? 0.5f + 0.5f * Mathf.Sin(Time.time * 3f) : 0.6f;
            grips[i] = Mathf.Lerp(grips[i], goal, ChoreKit.Near(18f, delta));
            Vector3 foot = Outer[i];
            foot.y = Mathf.Lerp(GripLow, GripHigh, grips[i]);
            Sallies[i].localPosition = foot;
            RopeMesh.Cord cord = rope.Cords[i];
            (cord.Path[0], cord.Path[1], cord.Path[2]) = (new Vector3(foot.x, 0.05f, foot.z), Outer[i], Inner[i]);
            cord.Path[3] = Room.transform.InverseTransformPoint(Chandelier.TransformPoint(i == 0 ? -TiedAt : TiedAt, 0f, 0f));
            for (int k = 0; k < Rows; k++) cord.Wide[k] = 0.014f;
            if (!isPulled) continue;
            for (int hand = 0; hand < 2; hand++) ChoreHands.Now.Put(Mine == i ? Me : Holder(i), hand, Sallies[i], new Vector3(0f, hand == 0 ? 0.1f : -0.08f, 0f), Around(Vector3.up, i == 0 ? Vector3.right : Vector3.left), true);
        }
        rope.Show();
    }

    void Hear()
    {
        int all = State.IsOn ? State.Pulls[0] + State.Pulls[1] : 0;
        if (pulls >= 0 && all > pulls && IsOpen) for (int i = 0; i < 2; i++) if (IsHeld(i)) Sound("Pawl falls", Sallies[i].position, 0.8f, 0.94f + 0.02f * all);
        if (pulls >= 0 && pulls < Each && all >= Each) Sound("He looks up", Guest.position, 0.9f);
        pulls = Counted(all);
        if (crashes >= 0 && State.Crashes > crashes)
        {
            swings = 1f;
            Sound("Glass rains", Chandelier.position, 1f);
        }
        crashes = Counted(State.Crashes);
    }

    protected override void Finished()
    {
        (fell, falls, hasHeardFall) = (0f, 0f, false);
        Sound("Pawl falls", Chandelier.position, 1f, 0.7f);
    }
}
