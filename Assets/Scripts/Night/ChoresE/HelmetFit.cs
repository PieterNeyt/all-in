using System;
using UnityEngine;

[Serializable]
public class HelmetState : HeldState
{
    // Of every helmet: who has it in his arms or -1, its place on the rack, and the suit before which it lies on the floor or -1.
    public int[] Carrier = { -1, -1, -1, -1 }, Peg = { 0, 1, 2, 3 }, Lies = { -1, -1, -1, -1 };
    public bool[] IsPlaced = new bool[HelmetFit.Count];
    // Of every suit: how the helmet above it is turned, and how far it is pressed down.
    public Vector2[] Pose = new Vector2[HelmetFit.Count];
    // In which helmet something is left.
    public int Haunted;
}

// The armoury: four suits lost their helmets. The arms on the helmet say on which suit it belongs; turn the visor to the front and press it down. Alone it is a walk, and with a friend half of it.
[DefaultExecutionOrder(27)]
public class HelmetFit : HeldChore<HelmetState>
{
    // The first handles are the suits, then the helmets, then the rack.
    public const int Count = 4, Helmet = Count, Shelf = Count * 2;
    // Degrees of the helmet for one of the mouse, how straight it has to be, and degrees of the mouse to press it down.
    public const float PerDegree = 2.2f, Straight = 14f, ToPress = 34f;
    const float Backwards = 150f, Above = 0.07f, FallHeard = 14f, Falls = 0.5f, HairAfter = 2.2f, HairTakes = 1.6f;

    // On the neck of every suit; where one stands for it; where a helmet stands on the rack.
    public Transform[] Necks, StandAt, Pegs, Helmets;
    public Collider[] Touches;
    public Transform Rack, Hair;

    float turn, low, carried, hair;
    bool isPressed;
    int bent;
    int[] carrier;
    readonly float[] fell = new float[Count], lowered = new float[Count], turned = new float[Count];

    protected override int Handles => Count;
    protected override Vector3 Stand(int handle) => InRoom(handle < Count ? StandAt[handle] : Rack);

    int CarriedBy(int body) => Array.IndexOf(State.Carrier, body);
    int OnSuit(int helmet) => State.Carrier[helmet] < 0 ? -1 : Array.IndexOf(State.Hold, State.Carrier[helmet]);
    bool IsLying(int helmet) => State.Carrier[helmet] < 0 && !State.IsPlaced[helmet];
    // Next to each other when more than one lies before the same suit.
    Vector3 FloorAt(int helmet) => Necks[State.Lies[helmet]].TransformPoint((helmet - 1.5f) * 0.36f, 0f, 1.2f);

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        System.Random dice = Dice();
        for (int i = Count - 1; i > 0; i--)
        {
            int other = dice.Next(i + 1);
            (State.Peg[i], State.Peg[other]) = (State.Peg[other], State.Peg[i]);
        }
        State.Haunted = dice.Next(Count);
        for (int i = 0; i < Mathf.FloorToInt(much * Count + 0.01f); i++) State.IsPlaced[i] = true;
    }

    protected override void Did(HeldAsk ask, int body)
    {
        int mine = CarriedBy(body);
        if (ask.Which == Shelf)
        {
            if (mine >= 0 && CanWork(body, Stand(Shelf), Reach)) ToRack(mine);
        }
        else if (ask.Which is >= Helmet and < Shelf)
        {
            int helmet = ask.Which - Helmet;
            if (mine >= 0 || !IsLying(helmet) || !CanWork(body, State.Lies[helmet] < 0 ? Stand(Shelf) : Room.transform.InverseTransformPoint(FloorAt(helmet)), Reach)) return;
            (State.Carrier[helmet], State.Lies[helmet]) = (body, -1);
        }
        else if (ask.Which is >= 0 and < Count && mine >= 0 && State.Hold[ask.Which] == body)
        {
            if (ask.What == HeldWish.Move) State.Pose[ask.Which] = ask.By;
            else Press(mine, ask.Which);
        }
    }

    void Press(int helmet, int suit)
    {
        State.Carrier[helmet] = -1;
        if (helmet != suit)
        {
            State.Lies[helmet] = suit;
            Blunder(Stand(suit), FallHeard);
            return;
        }
        State.IsPlaced[helmet] = true;
        State.Much = Mathf.Max(State.Much, Array.FindAll(State.IsPlaced, on => on).Length / (float)Count);
    }

    void ToRack(int helmet) => (State.Carrier[helmet], State.Lies[helmet]) = (-1, -1);

    protected override void Go(float delta)
    {
        for (int i = 0; i < Count; i++)
        {
            if (State.Carrier[i] < 0 || CanWork(State.Carrier[i], Vector3.zero, float.PositiveInfinity)) continue;
            ToRack(i);
            Changed();
        }
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        int mine = CarriedBy(Me);
        if (handle == Shelf) return mine >= 0 ? "Put it back" : "";
        if (handle >= Helmet) return !IsLying(handle - Helmet) ? "" : mine >= 0 ? Prompts.No("One at a time") : Free("Take the helmet");
        if (State.IsPlaced[handle] || !MayGrab(handle)) return "";
        if (mine < 0) return Prompts.No("Its helmet is somewhere here");
        return Mine != handle ? "Put the helmet on" : Mathf.Abs(turn) > Straight ? "Turn the visor to the front" : "Press it down";
    }

    public override HandMove MoveOf(int handle) => handle >= Helmet ? HandMove.None : Mine != handle ? HandMove.Hold : Mathf.Abs(turn) > Straight ? HandMove.Sides : HandMove.Down;
    public override bool IsHeldAt(int handle) => handle < Helmet;

    public override void Use(int handle)
    {
        if (PromptOf(handle) is string prompt && (prompt == "" || Prompts.IsRefusal(prompt))) return;
        if (handle >= Helmet) Say(HeldWish.Step, handle);
        else base.Use(handle);
    }

    protected override void Grabbed(int handle)
    {
        (turn, low, isPressed) = ((Cast + handle) % 2 == 0 ? Backwards : -Backwards, 0f, false);
        Push(handle, new Vector2(turn, low));
    }

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        Lead(StandAt[Mine].position, Necks[Mine].position + Vector3.up * 0.15f, delta);
        Vector2 hands = Hands();
        if (CarriedBy(Me) < 0)
        {
            LetGo(Mine);
            return;
        }
        if (isPressed) return;
        if (low == 0f) turn = Mathf.Clamp(turn - hands.x * PerDegree, -180f, 180f);
        if (Mathf.Abs(turn) <= Straight) low = Mathf.Clamp01(low - hands.y / ToPress);
        if (low >= 1f)
        {
            isPressed = true;
            Say(HeldWish.Step, Mine);
        }
        else if (MayTell()) Push(Mine, new Vector2(turn, low));
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        if (Mine >= 0) bent = Mine;
        BendOver(Necks[bent].position + Vector3.up * 0.15f, 0.85f, 0.12f, delta);
        Hear();
        for (int i = 0; i < Count; i++)
        {
            fell[i] = State.Lies[i] < 0 ? 0f : fell[i] + delta;
            Touches[i].enabled = IsOpen && IsLying(i);
        }
        if (IsOpen && CarriedBy(Me) >= 0) Light.Show(0.3f, new Color(1f, 0.85f, 0.7f));
    }

    void Hear()
    {
        if (State.IsOn && carrier != null)
            for (int i = 0; i < Count; i++)
            {
                if (carrier[i] == State.Carrier[i]) continue;
                bool isPlaced = State.IsPlaced[i], hasFallen = State.Lies[i] >= 0;
                Sound(isPlaced ? "Helmet locks" : hasFallen ? "Helmet falls" : "Helmet lifted", isPlaced ? Necks[i].position : hasFallen ? FloorAt(i) : Rack.position, isPlaced || hasFallen ? 1f : 0.6f);
            }
        carrier = State.Night > 0 ? (int[])State.Carrier.Clone() : null;
    }

    // After everybody has moved.
    void LateUpdate()
    {
        for (int i = 0; i < Count; i++)
        {
            int body = State.Carrier[i];
            if (!State.IsOn || State.IsPlaced[i]) Helmets[i].SetPositionAndRotation(Necks[i].position, Necks[i].rotation);
            else if (IsOpen && body >= 0 && Crew.Now.IsPlaying(body) && !Crew.Now.IsGone(body) && IsHeard) Carry(i, body);
            else if (State.Lies[i] >= 0) Fall(i);
            else Helmets[i].SetPositionAndRotation(Pegs[State.Peg[i]].position, Pegs[State.Peg[i]].rotation);
        }
        HairOut(Time.deltaTime);
    }

    void Carry(int helmet, int body)
    {
        int suit = OnSuit(helmet);
        if (suit < 0)
        {
            // The brow to his own eyes: the arms are on it.
            ChoreCarry.Before(body, Helmets[helmet], Quaternion.Euler(-28f, 180f, 0f), 0.62f, 0.5f, 0.16f, 0.14f);
            (turned[helmet], lowered[helmet]) = (Backwards, 0f);
            return;
        }
        bool isMine = body == Me && Mine == suit;
        float before = turned[helmet], near = ChoreKit.Near(isMine ? 30f : 10f, Time.deltaTime);
        turned[helmet] = Mathf.Lerp(before, isMine ? turn : State.Pose[suit].x, near);
        lowered[helmet] = Mathf.Lerp(lowered[helmet], isMine ? low : State.Pose[suit].y, near);
        Transform neck = Necks[suit];
        float high = Above * (1f - lowered[helmet]);
        Helmets[helmet].SetPositionAndRotation(neck.TransformPoint(0f, high, 0f), neck.rotation * Quaternion.Euler(0f, turned[helmet], 0f));
        if (Mathf.Abs(turned[helmet] - before) > 25f * Time.deltaTime) Mixer.Here.Keep("Helmet turns", neck, 0.7f);
        Quaternion facing = Quaternion.Euler(0f, 180f, 0f);
        for (int hand = 0; hand < 2; hand++)
        {
            float side = hand == 0 ? -1f : 1f;
            ChoreHands.Now.Put(body, hand, neck, facing * new Vector3(side * 0.165f, 0f, 0f) + Vector3.up * (high + 0.06f), facing * ChoreHands.Flat(hand, new Vector3(0f, 0.2f, 0.98f), Vector3.left * side), false);
        }
    }

    // From the neck of the wrong suit to the floor before it.
    void Fall(int helmet)
    {
        Transform neck = Necks[State.Lies[helmet]];
        float t = Mathf.Clamp01(fell[helmet] / Falls);
        Vector3 from = neck.position + Vector3.up * 0.05f, to = FloorAt(helmet);
        to.y = Room.transform.position.y + 0.16f;
        Vector3 at = Vector3.Lerp(from, to, t);
        at.y = Mathf.Lerp(from.y, to.y, t * t);
        Helmets[helmet].SetPositionAndRotation(at, Quaternion.Slerp(neck.rotation, neck.rotation * Quaternion.Euler(0f, 35f * helmet - 50f, 84f), t));
    }

    // It slides out while the helmet is carried, and goes in again when it is pressed down.
    void HairOut(float delta)
    {
        int helmet = State.Haunted;
        bool isCarried = IsOpen && State.Carrier[helmet] >= 0;
        float before = carried;
        carried = isCarried ? carried + delta : 0f;
        if (before < HairAfter && carried >= HairAfter) Sound("Hair slides", Helmets[helmet].position, 0.8f);
        hair = !isCarried ? 0f : Mathf.MoveTowards(hair, carried < HairAfter ? 0f : 1f, delta / HairTakes);
        float shown = Mathf.SmoothStep(0f, 1f, hair) * (OnSuit(helmet) < 0 ? 1f : 1f - lowered[helmet]);
        Set(Hair, shown > 0.02f);
        // It hangs straight down, whatever the helmet does.
        Hair.SetPositionAndRotation(Helmets[helmet].TransformPoint(0f, 0.08f, 0f), Quaternion.Euler(0f, Helmets[helmet].eulerAngles.y, 0f));
        Hair.localScale = new Vector3(1f, Mathf.Max(0.02f, shown), 1f);
    }

    protected override void Finished() => Sound("Suits stand", Room.transform.TransformPoint(0f, 1f, 2f), 0.9f);
}
