using System;
using UnityEngine;

// The way out on both computers: what can be touched, and what that does to the bodies. What is allowed is up to EscapeRules.
[DefaultExecutionOrder(5)]
public class EscapeGame : Post<EscapeState, EscapeAsk>
{
    const float MouseSpeed = 0.09f, Reach = 2.2f, HoldReach = 2.6f, FlashEvery = 10f, HintAfter = 25f, DoorNear = 2.6f;

    public PipCamera Camera;
    // On both sides of the last door; the way past him goes over Beside.
    public Transform Inside, Beside, Outside;
    // Per body, and at the table per body and place: 0 0, 0 1, 1 0, 1 1.
    public Sitting[] VanSeats, TableSeats;
    // In front of the doors of the castle, and the head of whoever waves there.
    public Transform Landing, HostHead;

    readonly bool[] isSat = new bool[2];
    readonly int[] satAt = new int[2];
    readonly Sitting[] on = new Sitting[2];
    EscapeRules rules;
    EscapeSpot held;
    float untilFlash = 4f, passing, waited;
    int passes = -1;
    bool isForced;

    protected override string Line => "escape";

    public EscapeRules Rules => rules != null && rules.State == State ? rules : rules = new EscapeRules(State, Array.FindIndex(Stage.Bodies, b => b.Physique.IsStrong));

    protected override void Judge(EscapeAsk ask, int body)
    {
        if (Rules.Judge(ask, body)) Changed();
    }

    public void Wish(EscapeWish what, int which = 0) => Ask(new EscapeAsk { What = what, Which = which });

    // For the body that the computer plays.
    public void WishFor(int body, EscapeWish what, int which = 0) => Judge(new EscapeAsk { What = what, Which = which }, body);

    // By the story.
    public void Set(Action<EscapeState> change)
    {
        change(State);
        Changed();
    }

    public void Jump(EscapeStep step)
    {
        Rules.Jump(step);
        Changed();
    }

    public Sitting SeatOf(int body, int seat) => State.Step >= EscapeStep.Breakfast && State.Step != EscapeStep.Away ? TableSeats[body * 2 + seat] : VanSeats[body];

    public string PromptFor(EscapeSpot spot)
    {
        switch (spot.What)
        {
            case EscapeWish.TakeCamera: return State.Holder < 0 ? "Pick up the camera" : State.Holder == spot.Which && spot.Which != Me ? "Take the camera" : "";
            case EscapeWish.Slide: return State.Bolts[spot.Which] ? "" : Rules.CanSlide(Me, spot.Which) ? "Slide the bolt" : spot.Which == EscapeRules.HighBolt ? Prompts.Other("Only the tall one can reach this bolt") : Prompts.Other("Rusted. Only the big one can slide it");
            case EscapeWish.Pass: return Rules.CanPass(Me) ? "Squeeze past" : "";
            case EscapeWish.Sandwich: return State.HasSandwich || Stage.Me.Physique.IsStrong ? "" : "Give him his sandwich. Barnaby, extra egg";
            case EscapeWish.Hold: return State.IsGateOpen || State.Step != EscapeStep.Yard ? "" : (EscapeGrip)spot.Which == EscapeGrip.Gate ? "Push" : (EscapeGrip)spot.Which == EscapeGrip.WheelRight ? "Turn right" : "Turn left";
            case EscapeWish.Sit: return Rules.CanSit(Me, spot.Which) ? State.Step == EscapeStep.Breakfast ? "Sit down" : "Get in" : State.Step != EscapeStep.Yard || State.Seats[Me] >= 0 ? "" : Prompts.No(State.IsGateOpen ? "The other door is yours" : "First the gate");
            default: return "";
        }
    }

    public void Touch(EscapeSpot spot)
    {
        if (PromptFor(spot) == "") return;
        if (spot.What == EscapeWish.Hold) held = spot;
        Wish(spot.What, spot.What == EscapeWish.TakeCamera ? 0 : spot.Which);
    }

    protected override void Update()
    {
        if (Decides) Decide();
        LetGo();
        Pass();
        Sit();
        Hold();
        Play();
        base.Update();
    }

    void Decide()
    {
        if (Rules.Tick(Time.deltaTime)) Changed();
        untilFlash -= Time.deltaTime;
        if (untilFlash <= 0f)
        {
            untilFlash = FlashEvery;
            if (Rules.FlashAlone()) Changed();
        }
        if (IsAtDoors(Stage.Bodies[0]) && IsAtDoors(Stage.Bodies[1]) && Rules.GoBackIn()) Changed();
    }

    public bool IsAtDoors(Player body) => State.IsGateOpen && (body.transform.position - Landing.position).sqrMagnitude < DoorNear * DoorNear;

    // As long as the key is down and the hands reach it.
    void LetGo()
    {
        if (held == null) return;
        Vector3 eye = Stage.Me.Eye.position;
        if (Keys.Held(Do.Use) && Stage.Me.HasControl && !State.IsGateOpen && (held.GetComponent<Collider>().ClosestPoint(eye) - eye).sqrMagnitude < HoldReach * HoldReach) return;
        held = null;
        Wish(EscapeWish.LetGo);
    }

    // Sideways behind his back, where there is just enough room.
    void Pass()
    {
        if (State.Passing != passes) (passes, passing) = (State.Passing, 0f);
        if (passes < 0) return;
        passing += Time.deltaTime;
        Player body = Stage.Bodies[passes];
        if (body != Stage.Me && !ComputerBody.IsHere) return;
        bool isOut = State.IsOut[passes];
        Transform from = isOut ? Outside : Inside, to = isOut ? Inside : Outside;
        float t = Mathf.SmoothStep(0f, 1f, passing / EscapeRules.PassTime), over = 1f - t;
        Vector3 place = from.position * (over * over) + Beside.position * (2f * over * t) + to.position * (t * t);
        // With the face towards him.
        float turn = Mathf.LerpAngle(from.eulerAngles.y + (isOut ? 180f : 0f), Beside.eulerAngles.y, Mathf.Sin(t * Mathf.PI) * 1.2f);
        if (body == Stage.Me) turn = Mathf.LerpAngle(body.transform.eulerAngles.y, turn, 1f - Mathf.Exp(-3f * Time.deltaTime));
        body.Place(place, turn, Mathf.Lerp(body.State.Up, -18f * Mathf.Sin(t * Mathf.PI), 1f - Mathf.Exp(-3f * Time.deltaTime)));
    }

    void Sit()
    {
        for (int i = 0; i < 2; i++)
        {
            bool isSitting = State.Seats[i] >= 0;
            if (isSitting == isSat[i]) continue;
            isSat[i] = isSitting;
            if (isSitting)
            {
                satAt[i] = Time.frameCount;
                on[i] = SeatOf(i, State.Seats[i]);
                on[i].Sit(true);
                continue;
            }
            on[i].Sit(false);
            Transform eye = on[i].Eye;
            // Beside the chair, or beside the van.
            Player body = Stage.Bodies[i];
            if (body == Stage.Me || ComputerBody.IsHere) body.Place(on[i].transform.position, eye.eulerAngles.y, 0f);
        }
    }

    // Whoever sits or squeezes past does not walk.
    void Hold()
    {
        bool isHeld = State.Passing == Me || State.Seats[Me] >= 0;
        if (isHeld && Stage.Me.HasControl) (Stage.Me.HasControl, isForced) = (false, true);
        else if (!isHeld && isForced) (Stage.Me.HasControl, isForced) = (true, false);
    }

    void Play()
    {
        Player me = Stage.Me;
        bool isSitting = State.Seats[Me] >= 0 && on[Me] != null && Time.timeScale > 0f, isPressed = Keys.Down(Do.Use);
        if (isSitting)
        {
            on[Me].Look(Keys.Turn(MouseSpeed, Time.deltaTime));
            bool canStand = State.Step == EscapeStep.Yard || State.Step == EscapeStep.Breakfast;
            me.Say(canStand ? $"{Prompts.Key(Do.Use)} Get up" : "");
            if (canStand && isPressed && Time.frameCount > satAt[Me]) Wish(EscapeWish.Stand);
            return;
        }
        if (!me.HasControl) return;
        bool canWave = State.HostWave > 0 && State.Step == EscapeStep.Yard && Vector3.Angle(me.Eye.forward, HostHead.position - me.Eye.position) < 9f;
        if (canWave) Tell($"{Prompts.Key(Do.Use)} Wave back", 0.1f);
        if (State.Holder == Me) Camera.Browse();
        if (isPressed && held == null && !IsTouching(me))
        {
            if (canWave) Wish(EscapeWish.Wave);
            else if (State.Holder == Me) Camera.Press(me.Eye);
        }
        Help();
    }

    bool IsTouching(Player me)
    {
        if (!Physics.Raycast(me.Eye.position, me.Eye.forward, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        IUsable usable = hit.collider.GetComponentInParent<IUsable>();
        return usable != null && usable.Prompt != "";
    }

    int helpedStep;

    public bool HasCamera => State.Holder == Me;

    public string HintNow
    {
        get
        {
            bool isStrong = Stage.Me.Physique.IsStrong;
            switch (State.Step)
            {
                case EscapeStep.Frames:
                    if (State.Holder < 0) return "Something flashes on the floor";
                    if (State.Holder == Me && !State.HasSeenLast) return $"{Prompts.Key(Keys.IsPad ? Do.NextPage : Do.Slot2)} Look through all the photos";
                    if (State.Bolts[isStrong ? EscapeRules.LowBolt : EscapeRules.HighBolt]) return "The other bolt is for the other one";
                    return isStrong ? "Two bolts on the door. The low one is yours" : "Two bolts on the door. The high one is yours";
                case EscapeStep.LastDoor: return State.IsOut[Me] ? "Wait for the other one" : "Squeeze past him, one by one";
                case EscapeStep.Yard: return State.IsGateOpen ? "The van is over there" : "One turns the wheel and holds it, one pushes the gate. A photo shows the way to turn";
                case EscapeStep.Breakfast: return "Two chairs are empty";
                default: return "";
            }
        }
    }

    // A few words, and only for whoever takes long. After the gate they choose for themselves.
    void Help()
    {
        int now = (int)State.Step * 100 + (State.Holder == Me ? 1 : 0) + (State.Bolts[0] != State.Bolts[1] ? 2 : 0) + (State.IsGateOpen ? 4 : 0);
        if (now != helpedStep)
        {
            (helpedStep, waited) = (now, 0f);
        }
        waited += Time.deltaTime;
        if (waited < HintAfter) return;
        waited = 0f;
        if (!State.IsGateOpen) Tell(HintNow, 5f);
    }
}
